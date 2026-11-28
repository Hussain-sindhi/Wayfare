using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public interface IExpenseClaimRepository
    {
        Task<long> NextClaimSequenceAsync(CancellationToken ct = default);
        Task AddAsync(ExpenseClaim claim, CancellationToken ct = default);

        // Tracked, with Items, ApprovalSteps (+Approver), Employee and TravelRequest loaded.
        Task<ExpenseClaim?> GetByIdAsync(int id, CancellationToken ct = default);

        Task<(List<ExpenseClaim> Items, int TotalCount)> GetMineAsync(
            int employeeId, ClaimStatus? status, int page, int pageSize, CancellationToken ct = default);

        // Oldest first. Used for the Finance queue.
        Task<(List<ExpenseClaim> Items, int TotalCount)> GetByStatusAsync(
            ClaimStatus status, int page, int pageSize, CancellationToken ct = default);

        // True if the trip already has a claim that is not Rejected.
        Task<bool> HasActiveClaimAsync(int travelRequestId, CancellationToken ct = default);

        // Tracked. Loads the step, its claim, and every sibling step of that claim.
        Task<ApprovalStep?> GetStepForDecisionAsync(int stepId, CancellationToken ct = default);

        // Read-only. Pending steps this person can act on now (earlier tiers already approved).
        Task<List<ApprovalStep>> GetPendingStepsForAsync(int employeeId, CancellationToken ct = default);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
