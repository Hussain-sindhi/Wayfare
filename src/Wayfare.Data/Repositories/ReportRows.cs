using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    // Plain result rows for reports. Business turns them into DTOs.
    public record DepartmentSpendRow(
        int DepartmentId, string Name, string CostCenter, decimal AnnualTravelBudget,
        int ApprovedTripCount, decimal ApprovedTripEstimate, decimal ClaimedAmount, decimal PaidAmount);

    public record TripViolationRow(
        int Id, string RequestNumber, string EmployeeName, string Department,
        decimal EstimatedCost, RequestStatus Status, string? ViolationNotes, DateTime CreatedAt);

    public record ClaimViolationRow(
        int Id, string ClaimNumber, string EmployeeName, string Department,
        decimal TotalAmount, ClaimStatus Status, int ViolatingItemCount, DateTime CreatedAt);

    public record PendingReimbursementRow(
        int Id, string ClaimNumber, string EmployeeName, string Department,
        decimal TotalAmount, decimal AdvanceAdjusted, ClaimStatus Status, DateTime WaitingSince);

    public record AuditLogRow(
        long Id, string EntityName, int EntityId, string Action,
        string? OldValues, string? NewValues, string? UserId, string? UserEmail, DateTime Timestamp);
}
