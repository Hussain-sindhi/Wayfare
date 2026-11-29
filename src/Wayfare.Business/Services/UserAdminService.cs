using FluentValidation;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class UserAdminService(
        IUserAdminRepository users,
        IEmployeeRepository employees,
        IDepartmentRepository departments,
        IPolicyRepository policies,
        IIdentityGateway identity,
        IRefreshTokenRepository refreshTokens,
        IValidator<UserCreateDto> createValidator,
        IValidator<UserUpdateDto> updateValidator,
        IValidator<UserResetPasswordDto> resetValidator,
        TimeProvider time) : IUserAdminService
    {
        // Losing the last active holder of these roles would break the system (no admin, or tier-3 approval impossible).
        private static readonly string[] ProtectedRoles = { Roles.Admin, Roles.Executive };

        // ------------------------------------------------------------ read

        public async Task<PagedResult<UserDto>> GetPageAsync(UserQuery query, CancellationToken ct = default)
        {
            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, Limits.MaxPageSize);

            var (rows, total) = await users.GetPageAsync(query.Search, query.DepartmentId, query.Role, query.IsActive, page, pageSize, ct);

            return new PagedResult<UserDto>
            {
                Items = rows.Select(ToDto).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<UserDto> GetAsync(int id, CancellationToken ct = default) =>
            ToDto(await users.GetRowAsync(id, ct) ?? throw new NotFoundException($"Employee {id} was not found."));

        // ------------------------------------------------------------ create

        public async Task<UserDto> CreateAsync(UserCreateDto dto, CancellationToken ct = default)
        {
            await createValidator.ValidateAndThrowAsync(dto, ct);

            var email = dto.Email.Trim().ToLowerInvariant();
            var code = dto.EmployeeCode.Trim().ToUpperInvariant();
            var grade = dto.Grade.Trim().ToUpperInvariant();
            var roles = dto.Roles.Distinct().ToList();

            if (await users.EmailExistsAsync(email, null, ct))
                throw new BusinessRuleException($"The email {email} is already used by another employee.");
            if (await users.CodeExistsAsync(code, null, ct))
                throw new BusinessRuleException($"Employee code {code} is already in use.");

            await EnsureDepartmentAndGradeAsync(dto.DepartmentId, grade, ct);
            await EnsureManagerAsync(null, dto.ManagerId, ct);

            var userId = await identity.CreateUserAsync(email, dto.Password, ct);

            var employee = new Employee
            {
                EmployeeCode = code,
                FullName = dto.FullName.Trim(),
                Email = email,
                Grade = grade,
                DepartmentId = dto.DepartmentId,
                ManagerId = dto.ManagerId,
                IdentityUserId = userId,
                IsActive = true
            };

            try
            {
                await identity.SetRolesAsync(userId, roles, ct);
                await users.AddAsync(employee, ct);
                await users.SaveChangesAsync(ct);
            }
            catch
            {
                // Never leave a login behind that has no employee record.
                users.Detach(employee);
                await identity.DeleteUserAsync(userId, CancellationToken.None);
                throw;
            }

            return await GetAsync(employee.Id, ct);
        }

        // ------------------------------------------------------------ update

        public async Task<UserDto> UpdateAsync(int actingEmployeeId, int id, UserUpdateDto dto, CancellationToken ct = default)
        {
            await updateValidator.ValidateAndThrowAsync(dto, ct);

            var employee = await users.GetForUpdateAsync(id, ct)
                ?? throw new NotFoundException($"Employee {id} was not found.");
            var rowVersion = RowVersionHelper.Decode(dto.RowVersion);
            var grade = dto.Grade.Trim().ToUpperInvariant();
            var roles = dto.Roles.Distinct().ToList();

            await EnsureDepartmentAndGradeAsync(dto.DepartmentId, grade, ct);
            await EnsureManagerAsync(id, dto.ManagerId, ct);

            var currentRoles = await identity.GetRolesAsync(employee.IdentityUserId, ct);

            foreach (var protectedRole in ProtectedRoles)
            {
                if (!currentRoles.Contains(protectedRole) || roles.Contains(protectedRole)) continue;

                if (protectedRole == Roles.Admin && id == actingEmployeeId)
                    throw new BusinessRuleException("You cannot remove your own Admin role.");
                if (employee.IsActive && await users.CountActiveInRoleAsync(protectedRole, id, ct) == 0)
                    throw new BusinessRuleException($"At least one active {protectedRole} must remain.");
            }

            if (employee.DepartmentId != dto.DepartmentId && await employees.GetDepartmentIdHeadedByAsync(id, ct) is not null)
                throw new BusinessRuleException("This employee heads a department. Assign a new head before moving them.");

            users.SetOriginalRowVersion(employee, rowVersion);
            employee.FullName = dto.FullName.Trim();
            employee.Grade = grade;
            employee.DepartmentId = dto.DepartmentId;
            employee.ManagerId = dto.ManagerId;

            // Employee row first, so a stale RowVersion (HTTP 409) is detected before any role is touched.
            await users.SaveChangesAsync(ct);

            var rolesChanged = !currentRoles.OrderBy(r => r).SequenceEqual(roles.OrderBy(r => r));
            if (rolesChanged)
                await identity.SetRolesAsync(employee.IdentityUserId, roles, ct);

            return await GetAsync(id, ct);
        }

        // ------------------------------------------------------------ activate / deactivate

        public async Task<UserDto> DeactivateAsync(int actingEmployeeId, int id, CancellationToken ct = default)
        {
            var employee = await users.GetForUpdateAsync(id, ct)
                ?? throw new NotFoundException($"Employee {id} was not found.");

            if (id == actingEmployeeId)
                throw new BusinessRuleException("You cannot deactivate your own account.");
            if (!employee.IsActive)
                return await GetAsync(id, ct);

            if (await employees.GetDepartmentIdHeadedByAsync(id, ct) is not null)
                throw new BusinessRuleException("This employee heads a department. Assign a new head first.");

            var reports = await users.CountActiveDirectReportsAsync(id, ct);
            if (reports > 0)
                throw new BusinessRuleException($"{reports} active employee(s) report to this person. Reassign them first.");

            var roles = await identity.GetRolesAsync(employee.IdentityUserId, ct);
            foreach (var protectedRole in ProtectedRoles)
            {
                if (roles.Contains(protectedRole) && await users.CountActiveInRoleAsync(protectedRole, id, ct) == 0)
                    throw new BusinessRuleException($"This is the last active {protectedRole}; at least one must remain.");
            }

            employee.IsActive = false;
            await users.SaveChangesAsync(ct);
            await refreshTokens.RevokeAllForUserAsync(employee.IdentityUserId, time.GetUtcNow().UtcDateTime, ct);

            return await GetAsync(id, ct);
        }

        public async Task<UserDto> ActivateAsync(int id, CancellationToken ct = default)
        {
            var employee = await users.GetForUpdateAsync(id, ct)
                ?? throw new NotFoundException($"Employee {id} was not found.");

            if (!employee.IsActive)
            {
                employee.IsActive = true;
                await users.SaveChangesAsync(ct);
            }
            return await GetAsync(id, ct);
        }

        public async Task ResetPasswordAsync(int id, UserResetPasswordDto dto, CancellationToken ct = default)
        {
            await resetValidator.ValidateAndThrowAsync(dto, ct);

            var employee = await users.GetForUpdateAsync(id, ct)
                ?? throw new NotFoundException($"Employee {id} was not found.");

            await identity.ResetPasswordAsync(employee.IdentityUserId, dto.NewPassword, ct);
            await refreshTokens.RevokeAllForUserAsync(employee.IdentityUserId, time.GetUtcNow().UtcDateTime, ct);
        }

        // ------------------------------------------------------------ helpers

        // The department must exist, and the grade must have a policy there; otherwise the person could never submit a request.
        private async Task EnsureDepartmentAndGradeAsync(int departmentId, string grade, CancellationToken ct)
        {
            if (!await departments.ExistsAsync(departmentId, ct))
                throw new NotFoundException($"Department {departmentId} was not found.");

            var candidates = await policies.GetCandidatesAsync(departmentId, grade, ct);
            if (candidates.Count == 0)
                throw new BusinessRuleException($"No travel policy exists for grade {grade}. Create one before assigning this grade.");
        }

        private async Task EnsureManagerAsync(int? employeeId, int? managerId, CancellationToken ct)
        {
            if (managerId is null) return;

            if (managerId == employeeId)
                throw new BusinessRuleException("An employee cannot be their own manager.");

            var manager = await employees.GetByIdAsync(managerId.Value, ct)
                ?? throw new NotFoundException($"Manager {managerId} was not found.");
            if (!manager.IsActive)
                throw new BusinessRuleException("The manager must be an active employee.");

            // Walk up the manager's own line: meeting the employee would create a loop.
            if (employeeId is not null)
            {
                var current = manager;
                for (var hops = 0; hops < 50 && current?.ManagerId is not null; hops++)
                {
                    if (current.ManagerId == employeeId)
                        throw new BusinessRuleException("That manager reports (directly or indirectly) to this employee, which would create a loop.");
                    current = await employees.GetByIdAsync(current.ManagerId.Value, ct);
                }
            }
        }

        private static UserDto ToDto(UserRow r) => new()
        {
            Id = r.Id,
            EmployeeCode = r.EmployeeCode,
            FullName = r.FullName,
            Email = r.Email,
            Grade = r.Grade,
            DepartmentId = r.DepartmentId,
            DepartmentName = r.DepartmentName,
            ManagerId = r.ManagerId,
            ManagerName = r.ManagerName,
            IsActive = r.IsActive,
            Roles = r.Roles.ToList(),
            RowVersion = Convert.ToBase64String(r.RowVersion)
        };
    }
}
