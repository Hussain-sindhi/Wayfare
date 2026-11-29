using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Data.Repositories
{
    public interface IReportRepository
    {
        Task<List<DepartmentSpendRow>> GetDepartmentSpendAsync(
            DateTime? fromDate, DateTime? toDate, int? departmentId, CancellationToken ct = default);

        Task<List<TripViolationRow>> GetTripViolationsAsync(
            DateTime? fromDate, DateTime? toDate, int? departmentId, int top, CancellationToken ct = default);

        Task<List<ClaimViolationRow>> GetClaimViolationsAsync(
            DateTime? fromDate, DateTime? toDate, int? departmentId, int top, CancellationToken ct = default);

        Task<List<PendingReimbursementRow>> GetPendingReimbursementsAsync(CancellationToken ct = default);
    }
}
