using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;

namespace Wayfare.Business.Validators
{
    // ---------- policies ----------

    public abstract class PolicyLimitsRules<T> : AbstractValidator<T> where T : PolicyLimitsDto
    {
        protected PolicyLimitsRules()
        {
            RuleFor(x => x.MaxHotelPerNight).InclusiveBetween(0m, 10_000_000m);
            RuleFor(x => x.MaxMealPerDay).InclusiveBetween(0m, 10_000_000m);
            RuleFor(x => x.MaxLocalTransportPerDay).InclusiveBetween(0m, 10_000_000m);
            RuleFor(x => x.AllowedFlightClass).IsInEnum();
            RuleFor(x => x.AdvanceBookingDays).InclusiveBetween(0, 365);
            RuleFor(x => x.ManagerOnlyLimit).InclusiveBetween(0m, 100_000_000m);
            RuleFor(x => x.ExecutiveApprovalAbove).InclusiveBetween(0m, 100_000_000m)
                .GreaterThanOrEqualTo(x => x.ManagerOnlyLimit)
                .WithMessage("The executive threshold cannot be lower than the manager-only limit.");
        }
    }

    public class PolicyCreateValidator : PolicyLimitsRules<PolicyCreateDto>
    {
        public PolicyCreateValidator()
        {
            RuleFor(x => x.Grade).NotEmpty().MaximumLength(20);
            RuleFor(x => x.DepartmentId).GreaterThan(0).When(x => x.DepartmentId.HasValue);
        }
    }

    public class PolicyUpdateValidator : PolicyLimitsRules<PolicyUpdateDto>
    {
        public PolicyUpdateValidator()
        {
            RuleFor(x => x.RowVersion).NotEmpty().WithMessage("RowVersion is required to update a policy.");
        }
    }

    // ---------- departments ----------

    public class DepartmentCreateValidator : AbstractValidator<DepartmentCreateDto>
    {
        public DepartmentCreateValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.CostCenter).NotEmpty().MaximumLength(30);
            RuleFor(x => x.AnnualTravelBudget).InclusiveBetween(0m, 1_000_000_000m);
        }
    }

    public class DepartmentUpdateValidator : AbstractValidator<DepartmentUpdateDto>
    {
        public DepartmentUpdateValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.CostCenter).NotEmpty().MaximumLength(30);
            RuleFor(x => x.AnnualTravelBudget).InclusiveBetween(0m, 1_000_000_000m);
            RuleFor(x => x.HeadEmployeeId).GreaterThan(0).When(x => x.HeadEmployeeId.HasValue);
            RuleFor(x => x.RowVersion).NotEmpty().WithMessage("RowVersion is required to update a department.");
        }
    }

    // ---------- users ----------

    public abstract class UserSaveRules<T> : AbstractValidator<T> where T : UserSaveDto
    {
        protected UserSaveRules()
        {
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.Grade).NotEmpty().MaximumLength(20);
            RuleFor(x => x.DepartmentId).GreaterThan(0);
            RuleFor(x => x.ManagerId).GreaterThan(0).When(x => x.ManagerId.HasValue);
            RuleFor(x => x.Roles).NotEmpty().WithMessage("Assign at least one role.");
            RuleForEach(x => x.Roles)
                .Must(role => Roles.All.Contains(role))
                .WithMessage("'{PropertyValue}' is not a valid role.");
        }
    }

    public class UserCreateValidator : UserSaveRules<UserCreateDto>
    {
        public UserCreateValidator()
        {
            RuleFor(x => x.EmployeeCode).NotEmpty().MaximumLength(30)
                .Matches("^[A-Za-z0-9-]+$").WithMessage("Employee code can contain letters, digits and hyphens only.");
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
            RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        }
    }

    public class UserUpdateValidator : UserSaveRules<UserUpdateDto>
    {
        public UserUpdateValidator()
        {
            RuleFor(x => x.RowVersion).NotEmpty().WithMessage("RowVersion is required to update a user.");
        }
    }

    public class UserResetPasswordValidator : AbstractValidator<UserResetPasswordDto>
    {
        public UserResetPasswordValidator()
        {
            RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8);
        }
    }
}
