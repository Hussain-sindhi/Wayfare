using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Constants;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Dtos
{
    // ===================== policies =====================

    public class PolicyLimitsDto
    {
        public decimal MaxHotelPerNight { get; set; }
        public decimal MaxMealPerDay { get; set; }
        public decimal MaxLocalTransportPerDay { get; set; }
        public FlightClass AllowedFlightClass { get; set; }
        public int AdvanceBookingDays { get; set; }
        public decimal ManagerOnlyLimit { get; set; }
        public decimal ExecutiveApprovalAbove { get; set; }
    }

    public class PolicyCreateDto : PolicyLimitsDto
    {
        public int? DepartmentId { get; set; }   // null = company-wide
        public string Grade { get; set; } = string.Empty;
    }

    public class PolicyUpdateDto : PolicyLimitsDto
    {
        public string RowVersion { get; set; } = string.Empty;
    }

    public class PolicyQuery
    {
        public int? DepartmentId { get; set; }
        public bool CompanyWideOnly { get; set; }
    }

    public class PolicyDto : PolicyLimitsDto
    {
        public int Id { get; set; }
        public int? DepartmentId { get; set; }
        public string? DepartmentName { get; set; }
        public bool IsCompanyWide { get; set; }
        public string Grade { get; set; } = string.Empty;
        public string RowVersion { get; set; } = string.Empty;
    }

    // ===================== departments =====================

    public class DepartmentCreateDto
    {
        public string Name { get; set; } = string.Empty;
        public string CostCenter { get; set; } = string.Empty;
        public decimal AnnualTravelBudget { get; set; }
    }

    public class DepartmentUpdateDto : DepartmentCreateDto
    {
        public int? HeadEmployeeId { get; set; }
        public string RowVersion { get; set; } = string.Empty;
    }

    public class DepartmentDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CostCenter { get; set; } = string.Empty;
        public decimal AnnualTravelBudget { get; set; }
        public int? HeadEmployeeId { get; set; }
        public string? HeadName { get; set; }
        public string RowVersion { get; set; } = string.Empty;
    }

    public class DepartmentLookupDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    // ===================== users =====================

    public class UserSaveDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Grade { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public int? ManagerId { get; set; }
        public List<string> Roles { get; set; } = new();
    }

    public class UserCreateDto : UserSaveDto
    {
        public string EmployeeCode { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;   // initial password, set by Admin
    }

    public class UserUpdateDto : UserSaveDto
    {
        public string RowVersion { get; set; } = string.Empty;
    }

    public class UserResetPasswordDto
    {
        public string NewPassword { get; set; } = string.Empty;
    }

    public class UserQuery
    {
        public string? Search { get; set; }
        public int? DepartmentId { get; set; }
        public string? Role { get; set; }
        public bool? IsActive { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = Limits.DefaultPageSize;
    }

    public class UserDto
    {
        public int Id { get; set; }   // the employee id (this is what "employeeId" means everywhere else)
        public string EmployeeCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Grade { get; set; } = string.Empty;
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int? ManagerId { get; set; }
        public string? ManagerName { get; set; }
        public bool IsActive { get; set; }
        public List<string> Roles { get; set; } = new();
        public string RowVersion { get; set; } = string.Empty;
    }
}
