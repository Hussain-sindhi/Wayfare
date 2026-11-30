using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public class ApprovalRepository(AppDbContext db) : IApprovalRepository
    {
        public Task<ApprovalStep?> GetStepForDecisionAsync(int stepId, CancellationToken ct = default) =>
        db.ApprovalSteps
            .Include(s => s.TravelRequest!).ThenInclude(r => r.ApprovalSteps)
            .FirstOrDefaultAsync(s => s.Id == stepId, ct);

        public Task<List<ApprovalStep>> GetPendingForAsync(int employeeId, CancellationToken ct = default) =>
            db.ApprovalSteps.AsNoTrackingWithIdentityResolution()
                .Where(s => s.Decision == ApprovalDecision.Pending
                            && (s.ApproverId == employeeId || s.DelegatedToId == employeeId)
                            && s.TravelRequest!.Status == RequestStatus.InApproval
                            && !db.ApprovalSteps.Any(o => o.TravelRequestId == s.TravelRequestId
                                                          && o.Sequence < s.Sequence
                                                          && o.Decision != ApprovalDecision.Approved))
                .Include(s => s.TravelRequest!).ThenInclude(r => r.Employee)
                .Include(s => s.TravelRequest!).ThenInclude(r => r.Segments)
                .Include(s => s.TravelRequest!).ThenInclude(r => r.ApprovalSteps).ThenInclude(a => a.Approver)
                .AsSplitQuery()
                .OrderBy(s => s.DueAt).ThenBy(s => s.Id)
                .ToListAsync(ct);

        public Task<List<ApprovalStep>> GetOverdueStepsAsync(DateTime asOfUtc, CancellationToken ct = default) =>
    db.ApprovalSteps
        .Include(s => s.TravelRequest!).ThenInclude(r => r.ApprovalSteps)
        .Include(s => s.TravelRequest!).ThenInclude(r => r.Employee)
        .Where(s => s.Decision == ApprovalDecision.Pending
                    && s.DueAt != null && s.DueAt < asOfUtc
                    && s.TravelRequest!.Status == RequestStatus.InApproval)
        .AsSplitQuery()
        .ToListAsync(ct);

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    }
}