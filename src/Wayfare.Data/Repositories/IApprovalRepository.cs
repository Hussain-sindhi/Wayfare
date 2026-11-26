using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public interface IApprovalRepository
    {
        // Tracked. Loads the step, its request, and every sibling step of that request.
        Task<ApprovalStep?> GetStepForDecisionAsync(int stepId, CancellationToken ct = default);

        // Read-only. Only steps the person can act on right now:
        // Pending, request InApproval, and every earlier tier already Approved.
        Task<List<ApprovalStep>> GetPendingForAsync(int employeeId, CancellationToken ct = default);

        // Tracked. Pending steps past DueAt on requests that are InApproval.
        Task<List<ApprovalStep>> GetOverdueStepsAsync(DateTime asOfUtc, CancellationToken ct = default);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
