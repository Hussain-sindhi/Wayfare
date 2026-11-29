using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Constants;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Dtos
{
    public class ReportQuery
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int? DepartmentId { get; set; }
        public int Top { get; set; } = Limits.DefaultReportRows;
    }

    public class DepartmentSpendDto
    {
        public int DepartmentId { get; set; }
        public string Department { get; set; } = string.Empty;
        public string CostCenter { get; set; } = string.Empty;
        public decimal AnnualTravelBudget { get; set; }
        public int ApprovedTripCount { get; set; }
        public decimal ApprovedTripEstimate { get; set; }
        public decimal ClaimedAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal BudgetUsedPercent { get; set; }   // claimed / annual budget, regardless of the date range
    }

    public class SpendByDepartmentReportDto
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public string Currency { get; set; } = Limits.BaseCurrency;
        public List<DepartmentSpendDto> Items { get; set; } = new();
        public decimal TotalClaimed { get; set; }
        public decimal TotalPaid { get; set; }
    }

    public class TripViolationDto
    {
        public int Id { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public decimal EstimatedCost { get; set; }
        public RequestStatus Status { get; set; }
        public string? ViolationNotes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class ClaimViolationDto
    {
        public int Id { get; set; }
        public string ClaimNumber { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public ClaimStatus Status { get; set; }
        public int ViolatingItemCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class PolicyViolationsReportDto
    {
        public List<TripViolationDto> TravelRequests { get; set; } = new();
        public List<ClaimViolationDto> Claims { get; set; } = new();
    }

    public class PendingReimbursementDto
    {
        public int Id { get; set; }
        public string ClaimNumber { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public decimal AdvanceAdjusted { get; set; }
        public decimal NetPayable { get; set; }
        public ClaimStatus Status { get; set; }
        public int DaysWaiting { get; set; }
    }

    public class PendingReimbursementsReportDto
    {
        public List<PendingReimbursementDto> Items { get; set; } = new();
        public int Count { get; set; }
        public decimal TotalNetPayable { get; set; }
        public decimal ReadyToPayNetPayable { get; set; }   // only claims already Approved by Finance
    }

    public class AuditLogQuery
    {
        public string? EntityName { get; set; }
        public int? EntityId { get; set; }
        public string? Action { get; set; }
        public string? UserId { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = Limits.DefaultAuditPageSize;
    }

    public class AuditLogDto
    {
        public long Id { get; set; }
        public string EntityName { get; set; } = string.Empty;
        public int EntityId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? OldValues { get; set; }
        public string? NewValues { get; set; }
        public string? UserId { get; set; }
        public string? UserLabel { get; set; }   // email, or "system" for background work
        public DateTime Timestamp { get; set; }
    }
}
