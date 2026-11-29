using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class ReportService(IReportRepository reports, IEmployeeRepository employees, TimeProvider time) : IReportService
    {
        public async Task<SpendByDepartmentReportDto> GetSpendByDepartmentAsync(
            int employeeId, bool canViewAll, ReportQuery query, CancellationToken ct = default)
        {
            var (fromDate, toDate) = ValidateRange(query);
            var departmentId = await ResolveScopeAsync(employeeId, canViewAll, query.DepartmentId, ct);

            var rows = await reports.GetDepartmentSpendAsync(fromDate, toDate, departmentId, ct);

            var items = rows.Select(r => new DepartmentSpendDto
            {
                DepartmentId = r.DepartmentId,
                Department = r.Name,
                CostCenter = r.CostCenter,
                AnnualTravelBudget = r.AnnualTravelBudget,
                ApprovedTripCount = r.ApprovedTripCount,
                ApprovedTripEstimate = r.ApprovedTripEstimate,
                ClaimedAmount = r.ClaimedAmount,
                PaidAmount = r.PaidAmount,
                BudgetUsedPercent = r.AnnualTravelBudget > 0
                    ? Math.Round(r.ClaimedAmount / r.AnnualTravelBudget * 100m, 1)
                    : 0m
            }).ToList();

            return new SpendByDepartmentReportDto
            {
                From = fromDate,
                To = toDate,
                Items = items,
                TotalClaimed = items.Sum(i => i.ClaimedAmount),
                TotalPaid = items.Sum(i => i.PaidAmount)
            };
        }

        public async Task<PolicyViolationsReportDto> GetPolicyViolationsAsync(
            int employeeId, bool canViewAll, ReportQuery query, CancellationToken ct = default)
        {
            var (fromDate, toDate) = ValidateRange(query);
            var departmentId = await ResolveScopeAsync(employeeId, canViewAll, query.DepartmentId, ct);
            var top = Math.Clamp(query.Top, 1, Limits.MaxReportRows);

            var trips = await reports.GetTripViolationsAsync(fromDate, toDate, departmentId, top, ct);
            var claims = await reports.GetClaimViolationsAsync(fromDate, toDate, departmentId, top, ct);

            return new PolicyViolationsReportDto
            {
                TravelRequests = trips.Select(t => new TripViolationDto
                {
                    Id = t.Id,
                    RequestNumber = t.RequestNumber,
                    EmployeeName = t.EmployeeName,
                    Department = t.Department,
                    EstimatedCost = t.EstimatedCost,
                    Status = t.Status,
                    ViolationNotes = t.ViolationNotes,
                    CreatedAt = t.CreatedAt
                }).ToList(),
                Claims = claims.Select(c => new ClaimViolationDto
                {
                    Id = c.Id,
                    ClaimNumber = c.ClaimNumber,
                    EmployeeName = c.EmployeeName,
                    Department = c.Department,
                    TotalAmount = c.TotalAmount,
                    Status = c.Status,
                    ViolatingItemCount = c.ViolatingItemCount,
                    CreatedAt = c.CreatedAt
                }).ToList()
            };
        }

        public async Task<PendingReimbursementsReportDto> GetPendingReimbursementsAsync(CancellationToken ct = default)
        {
            var today = time.GetUtcNow().UtcDateTime.Date;
            var rows = await reports.GetPendingReimbursementsAsync(ct);

            var items = rows.Select(r => new PendingReimbursementDto
            {
                Id = r.Id,
                ClaimNumber = r.ClaimNumber,
                EmployeeName = r.EmployeeName,
                Department = r.Department,
                TotalAmount = r.TotalAmount,
                AdvanceAdjusted = r.AdvanceAdjusted,
                NetPayable = r.TotalAmount - r.AdvanceAdjusted,
                Status = r.Status,
                DaysWaiting = Math.Max(0, (today - r.WaitingSince.Date).Days)
            }).ToList();

            return new PendingReimbursementsReportDto
            {
                Items = items,
                Count = items.Count,
                TotalNetPayable = items.Sum(i => i.NetPayable),
                ReadyToPayNetPayable = items.Where(i => i.Status == ClaimStatus.Approved).Sum(i => i.NetPayable)
            };
        }

        // ------------------------------------------------------------ helpers

        private static (DateTime? From, DateTime? To) ValidateRange(ReportQuery query)
        {
            var fromDate = query.From?.Date;
            var toDate = query.To?.Date;
            if (fromDate > toDate)
                throw new BusinessRuleException("The 'from' date cannot be after the 'to' date.");
            return (fromDate, toDate);
        }

        // Finance/Admin may look at any department. A department head is limited to their own.
        private async Task<int?> ResolveScopeAsync(int employeeId, bool canViewAll, int? requestedDepartmentId, CancellationToken ct)
        {
            if (canViewAll) return requestedDepartmentId;

            var headed = await employees.GetDepartmentIdHeadedByAsync(employeeId, ct)
                ?? throw new ForbiddenException("Only department heads, Finance and Admin can view reports.");

            if (requestedDepartmentId.HasValue && requestedDepartmentId.Value != headed)
                throw new ForbiddenException("You can only view reports for your own department.");

            return headed;
        }
    }
}
