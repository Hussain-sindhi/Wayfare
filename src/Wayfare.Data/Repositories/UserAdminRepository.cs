using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public class UserAdminRepository(AppDbContext db) : IUserAdminRepository
    {
        public async Task<(List<UserRow> Items, int TotalCount)> GetPageAsync(
            string? search, int? departmentId, string? role, bool? isActive, int page, int pageSize, CancellationToken ct = default)
        {
            var query = db.Employees.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(e => e.FullName.Contains(term) || e.Email.Contains(term) || e.EmployeeCode.Contains(term));
            }
            if (departmentId.HasValue) query = query.Where(e => e.DepartmentId == departmentId.Value);
            if (isActive.HasValue) query = query.Where(e => e.IsActive == isActive.Value);
            if (!string.IsNullOrWhiteSpace(role))
            {
                var roleName = role.Trim();
                query = query.Where(e => (from ur in db.UserRoles
                                          join r in db.Roles on ur.RoleId equals r.Id
                                          where ur.UserId == e.IdentityUserId && r.Name == roleName
                                          select 1).Any());
            }

            var total = await query.CountAsync(ct);
            var items = await Project(query.OrderBy(e => e.FullName).ThenBy(e => e.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize))
                .ToListAsync(ct);

            return (items, total);
        }

        public Task<UserRow?> GetRowAsync(int employeeId, CancellationToken ct = default) =>
            Project(db.Employees.AsNoTracking().Where(e => e.Id == employeeId)).FirstOrDefaultAsync(ct);

        public Task<Employee?> GetForUpdateAsync(int employeeId, CancellationToken ct = default) =>
            db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId, ct);

        public Task<bool> EmailExistsAsync(string email, int? excludeEmployeeId, CancellationToken ct = default) =>
            db.Employees.AnyAsync(e => e.Email == email && (excludeEmployeeId == null || e.Id != excludeEmployeeId), ct);

        public Task<bool> CodeExistsAsync(string employeeCode, int? excludeEmployeeId, CancellationToken ct = default) =>
            db.Employees.AnyAsync(e => e.EmployeeCode == employeeCode && (excludeEmployeeId == null || e.Id != excludeEmployeeId), ct);

        public Task<int> CountActiveInRoleAsync(string roleName, int? excludeEmployeeId, CancellationToken ct = default) =>
            (from e in db.Employees
             join ur in db.UserRoles on e.IdentityUserId equals ur.UserId
             join r in db.Roles on ur.RoleId equals r.Id
             where r.Name == roleName && e.IsActive && (excludeEmployeeId == null || e.Id != excludeEmployeeId)
             select e.Id).Distinct().CountAsync(ct);

        public Task<int> CountActiveDirectReportsAsync(int employeeId, CancellationToken ct = default) =>
            db.Employees.CountAsync(e => e.ManagerId == employeeId && e.IsActive, ct);

        public async Task AddAsync(Employee employee, CancellationToken ct = default) =>
            await db.Employees.AddAsync(employee, ct);

        public void Detach(Employee employee) => db.Entry(employee).State = EntityState.Detached;

        public void SetOriginalRowVersion(Employee employee, byte[] rowVersion) =>
            db.Entry(employee).Property(e => e.RowVersion).OriginalValue = rowVersion;

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

        private IQueryable<UserRow> Project(IQueryable<Employee> query) =>
            query.Select(e => new UserRow
            {
                Id = e.Id,
                EmployeeCode = e.EmployeeCode,
                FullName = e.FullName,
                Email = e.Email,
                Grade = e.Grade,
                DepartmentId = e.DepartmentId,
                DepartmentName = e.Department!.Name,
                ManagerId = e.ManagerId,
                ManagerName = e.Manager != null ? e.Manager.FullName : null,
                IsActive = e.IsActive,
                IdentityUserId = e.IdentityUserId,
                RowVersion = e.RowVersion,
                Roles = (from ur in db.UserRoles
                         join r in db.Roles on ur.RoleId equals r.Id
                         where ur.UserId == e.IdentityUserId
                         orderby r.Name
                         select r.Name).ToList()
            });
    }
}
