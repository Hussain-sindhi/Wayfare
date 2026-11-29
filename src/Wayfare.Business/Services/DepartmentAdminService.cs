using FluentValidation;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class DepartmentAdminService(
     IDepartmentRepository departments,
     IEmployeeRepository employees,
     IValidator<DepartmentCreateDto> createValidator,
     IValidator<DepartmentUpdateDto> updateValidator) : IDepartmentAdminService
    {
        public async Task<List<DepartmentDto>> GetAllAsync(CancellationToken ct = default) =>
            (await departments.GetAllAsync(ct)).Select(ToDto).ToList();

        public async Task<List<DepartmentLookupDto>> GetLookupAsync(CancellationToken ct = default) =>
            (await departments.GetAllAsync(ct)).Select(d => new DepartmentLookupDto { Id = d.Id, Name = d.Name }).ToList();

        public async Task<DepartmentDto> GetAsync(int id, CancellationToken ct = default) =>
            ToDto(await departments.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Department {id} was not found."));

        public async Task<DepartmentDto> CreateAsync(DepartmentCreateDto dto, CancellationToken ct = default)
        {
            await createValidator.ValidateAndThrowAsync(dto, ct);
            var name = dto.Name.Trim();
            var costCenter = dto.CostCenter.Trim().ToUpperInvariant();

            if (await departments.NameExistsAsync(name, null, ct))
                throw new BusinessRuleException($"A department named '{name}' already exists.");
            if (await departments.CostCenterExistsAsync(costCenter, null, ct))
                throw new BusinessRuleException($"Cost center '{costCenter}' is already used by another department.");

            var department = new Department { Name = name, CostCenter = costCenter, AnnualTravelBudget = dto.AnnualTravelBudget };
            await departments.AddAsync(department, ct);
            await departments.SaveChangesAsync(ct);

            return ToDto(await departments.GetByIdAsync(department.Id, ct) ?? department);
        }

        public async Task<DepartmentDto> UpdateAsync(int id, DepartmentUpdateDto dto, CancellationToken ct = default)
        {
            await updateValidator.ValidateAndThrowAsync(dto, ct);

            var department = await departments.GetByIdAsync(id, ct)
                ?? throw new NotFoundException($"Department {id} was not found.");
            var rowVersion = RowVersionHelper.Decode(dto.RowVersion);
            var name = dto.Name.Trim();
            var costCenter = dto.CostCenter.Trim().ToUpperInvariant();

            if (await departments.NameExistsAsync(name, id, ct))
                throw new BusinessRuleException($"A department named '{name}' already exists.");
            if (await departments.CostCenterExistsAsync(costCenter, id, ct))
                throw new BusinessRuleException($"Cost center '{costCenter}' is already used by another department.");

            if (dto.HeadEmployeeId is { } headId)
            {
                var head = await employees.GetByIdAsync(headId, ct)
                    ?? throw new NotFoundException($"Employee {headId} was not found.");
                if (!head.IsActive || head.DepartmentId != department.Id)
                    throw new BusinessRuleException("The head must be an active employee of this department.");
            }

            departments.SetOriginalRowVersion(department, rowVersion);
            department.Name = name;
            department.CostCenter = costCenter;
            department.AnnualTravelBudget = dto.AnnualTravelBudget;
            department.HeadEmployeeId = dto.HeadEmployeeId;

            await departments.SaveChangesAsync(ct);
            return ToDto(await departments.GetByIdAsync(id, ct) ?? department);
        }

        private static DepartmentDto ToDto(Department d) => new()
        {
            Id = d.Id,
            Name = d.Name,
            CostCenter = d.CostCenter,
            AnnualTravelBudget = d.AnnualTravelBudget,
            HeadEmployeeId = d.HeadEmployeeId,
            HeadName = d.HeadEmployee?.FullName,
            RowVersion = Convert.ToBase64String(d.RowVersion)
        };
    }
}
