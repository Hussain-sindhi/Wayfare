using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;


namespace Wayfare.Data.Repositories
{
    public class ReportRepository(AppDbContext db) : IReportRepository
    {
        public async Task<List<DepartmentSpendRow>> GetDepartmentSpendAsync(
            DateTime? fromDate, DateTime? toDate, int? departmentId, CancellationToken ct = default)
        {
            var departmentQuery = db.Departments.AsNoTracking().AsQueryable();
            if (departmentId.HasValue) departmentQuery = departmentQuery.Where(d => d.Id == departmentId.Value);
            var departments = await departmentQuery.OrderBy(d => d.Name).ToListAsync(ct);

            // Trips: approved estimates, filtered by trip start date.
            var tripStatuses = new[] { RequestStatus.Approved, RequestStatus.ItineraryRecorded, RequestStatus.Completed };
            var trips = db.TravelRequests.AsNoTracking().Where(r => tripStatuses.Contains(r.Status));
            if (fromDate.HasValue) trips = trips.Where(r => r.StartDate >= fromDate.Value);
            if (toDate.HasValue) trips = trips.Where(r => r.StartDate <= toDate.Value);

            var tripTotals = await trips
                .GroupBy(r => r.Employee!.DepartmentId)
                .Select(g => new { DepartmentId = g.Key, Count = g.Count(), Total = g.Sum(r => r.EstimatedCost) })
                .ToListAsync(ct);

            // Claims: approved or paid, filtered by creation date (toDate is inclusive).
            var claimStatuses = new[] { ClaimStatus.Approved, ClaimStatus.Paid };
            var toExclusive = toDate?.AddDays(1);
            var claims = db.ExpenseClaims.AsNoTracking().Where(c => claimStatuses.Contains(c.Status));
            if (fromDate.HasValue) claims = claims.Where(c => c.CreatedAt >= fromDate.Value);
            if (toExclusive.HasValue) claims = claims.Where(c => c.CreatedAt < toExclusive.Value);

            var claimTotals = await claims
                .GroupBy(c => c.Employee!.DepartmentId)
                .Select(g => new
                {
                    DepartmentId = g.Key,
                    Claimed = g.Sum(c => c.TotalAmount),
                    Paid = g.Sum(c => c.Status == ClaimStatus.Paid ? c.TotalAmount : 0m)
                })
                .ToListAsync(ct);

            return departments.Select(d =>
            {
                var t = tripTotals.FirstOrDefault(x => x.DepartmentId == d.Id);
                var c = claimTotals.FirstOrDefault(x => x.DepartmentId == d.Id);
                return new DepartmentSpendRow(
                    d.Id, d.Name, d.CostCenter, d.AnnualTravelBudget,
                    t?.Count ?? 0, t?.Total ?? 0m, c?.Claimed ?? 0m, c?.Paid ?? 0m);
            }).ToList();
        }

        public Task<List<TripViolationRow>> GetTripViolationsAsync(
            DateTime? fromDate, DateTime? toDate, int? departmentId, int top, CancellationToken ct = default)
        {
            var query = db.TravelRequests.AsNoTracking()
                .Where(r => r.HasPolicyViolation && r.Status != RequestStatus.Draft && r.Status != RequestStatus.Cancelled);

            if (departmentId.HasValue) query = query.Where(r => r.Employee!.DepartmentId == departmentId.Value);
            if (fromDate.HasValue) query = query.Where(r => r.StartDate >= fromDate.Value);
            if (toDate.HasValue) query = query.Where(r => r.StartDate <= toDate.Value);

            return query
                .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                .Take(top)
                .Select(r => new TripViolationRow(
                    r.Id, r.RequestNumber, r.Employee!.FullName, r.Employee.Department!.Name,
                    r.EstimatedCost, r.Status, r.ViolationNotes, r.CreatedAt))
                .ToListAsync(ct);
        }

        public Task<List<ClaimViolationRow>> GetClaimViolationsAsync(
            DateTime? fromDate, DateTime? toDate, int? departmentId, int top, CancellationToken ct = default)
        {
            var toExclusive = toDate?.AddDays(1);
            var query = db.ExpenseClaims.AsNoTracking()
                .Where(c => c.Status != ClaimStatus.Draft && c.Items.Any(i => i.IsPolicyViolation));

            if (departmentId.HasValue) query = query.Where(c => c.Employee!.DepartmentId == departmentId.Value);
            if (fromDate.HasValue) query = query.Where(c => c.CreatedAt >= fromDate.Value);
            if (toExclusive.HasValue) query = query.Where(c => c.CreatedAt < toExclusive.Value);

            return query
                .OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id)
                .Take(top)
                .Select(c => new ClaimViolationRow(
                    c.Id, c.ClaimNumber, c.Employee!.FullName, c.Employee.Department!.Name,
                    c.TotalAmount, c.Status, c.Items.Count(i => i.IsPolicyViolation), c.CreatedAt))
                .ToListAsync(ct);
        }

        public Task<List<PendingReimbursementRow>> GetPendingReimbursementsAsync(CancellationToken ct = default) =>
            db.ExpenseClaims.AsNoTracking()
                .Where(c => c.Status == ClaimStatus.FinanceReview || c.Status == ClaimStatus.Approved)
                .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
                .Select(c => new PendingReimbursementRow(
                    c.Id, c.ClaimNumber, c.Employee!.FullName, c.Employee.Department!.Name,
                    c.TotalAmount, c.AdvanceAdjusted, c.Status, c.UpdatedAt ?? c.CreatedAt))
                .ToListAsync(ct);
    }
}
