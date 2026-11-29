using FluentValidation;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class PolicyAdminService(
        IPolicyRepository policies,
        IDepartmentRepository departments,
        IValidator<PolicyCreateDto> createValidator,
        IValidator<PolicyUpdateDto> updateValidator) : IPolicyAdminService
    {
        public async Task<List<PolicyDto>> GetAllAsync(PolicyQuery query, CancellationToken ct = default) =>
            (await policies.GetAllAsync(query.DepartmentId, query.CompanyWideOnly, ct)).Select(ToDto).ToList();

        public async Task<PolicyDto> GetAsync(int id, CancellationToken ct = default) =>
            ToDto(await policies.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Policy {id} was not found."));

        public async Task<PolicyDto> CreateAsync(PolicyCreateDto dto, CancellationToken ct = default)
        {
            await createValidator.ValidateAndThrowAsync(dto, ct);
            var grade = dto.Grade.Trim().ToUpperInvariant();

            if (dto.DepartmentId is { } departmentId && !await departments.ExistsAsync(departmentId, ct))
                throw new NotFoundException($"Department {departmentId} was not found.");

            if (await policies.ExistsAsync(dto.DepartmentId, grade, null, ct))
                throw new BusinessRuleException(
                    $"A policy for grade {grade} already exists for {(dto.DepartmentId is null ? "the company" : "this department")}. Edit it instead.");

            var policy = new TravelPolicy { DepartmentId = dto.DepartmentId, Grade = grade };
            Apply(policy, dto);

            await policies.AddAsync(policy, ct);
            await policies.SaveChangesAsync(ct);

            return ToDto(await policies.GetByIdAsync(policy.Id, ct) ?? policy);
        }

        public async Task<PolicyDto> UpdateAsync(int id, PolicyUpdateDto dto, CancellationToken ct = default)
        {
            await updateValidator.ValidateAndThrowAsync(dto, ct);

            var policy = await policies.GetByIdAsync(id, ct)
                ?? throw new NotFoundException($"Policy {id} was not found.");
            var rowVersion = RowVersionHelper.Decode(dto.RowVersion);

            policies.SetOriginalRowVersion(policy, rowVersion);
            Apply(policy, dto);   // department and grade never change; create a new policy for that

            await policies.SaveChangesAsync(ct);
            return ToDto(await policies.GetByIdAsync(id, ct) ?? policy);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var policy = await policies.GetByIdAsync(id, ct)
                ?? throw new NotFoundException($"Policy {id} was not found.");

            if (policy.DepartmentId is null)
            {
                var relying = await policies.CountEmployeesRelyingOnCompanyPolicyAsync(policy.Grade, ct);
                if (relying > 0)
                    throw new BusinessRuleException(
                        $"{relying} active employee(s) of grade {policy.Grade} rely on this company-wide policy. " +
                        "Add department policies or change their grade first.");
            }

            policies.Remove(policy);
            await policies.SaveChangesAsync(ct);
        }

        private static void Apply(TravelPolicy policy, PolicyLimitsDto dto)
        {
            policy.MaxHotelPerNight = dto.MaxHotelPerNight;
            policy.MaxMealPerDay = dto.MaxMealPerDay;
            policy.MaxLocalTransportPerDay = dto.MaxLocalTransportPerDay;
            policy.AllowedFlightClass = dto.AllowedFlightClass;
            policy.AdvanceBookingDays = dto.AdvanceBookingDays;
            policy.ManagerOnlyLimit = dto.ManagerOnlyLimit;
            policy.ExecutiveApprovalAbove = dto.ExecutiveApprovalAbove;
        }

        private static PolicyDto ToDto(TravelPolicy p) => new()
        {
            Id = p.Id,
            DepartmentId = p.DepartmentId,
            DepartmentName = p.Department?.Name,
            IsCompanyWide = p.DepartmentId is null,
            Grade = p.Grade,
            MaxHotelPerNight = p.MaxHotelPerNight,
            MaxMealPerDay = p.MaxMealPerDay,
            MaxLocalTransportPerDay = p.MaxLocalTransportPerDay,
            AllowedFlightClass = p.AllowedFlightClass,
            AdvanceBookingDays = p.AdvanceBookingDays,
            ManagerOnlyLimit = p.ManagerOnlyLimit,
            ExecutiveApprovalAbove = p.ExecutiveApprovalAbove,
            RowVersion = Convert.ToBase64String(p.RowVersion)
        };
    }
}
