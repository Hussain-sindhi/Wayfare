using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Logging;
using Wayfare.Business.Constants;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class EscalationService(
                    IApprovalRepository approvals,
                    IEmployeeRepository employees,
                    INotificationService notifications,
                    TimeProvider time,
                    ILogger<EscalationService> logger) : IEscalationService
    {
        public async Task<int> EscalateOverdueStepsAsync(CancellationToken ct = default)
        {
            var now = time.GetUtcNow().UtcDateTime;
            var overdue = await approvals.GetOverdueStepsAsync(now, ct);
            var escalated = 0;

            foreach (var step in overdue)
            {
                var request = step.TravelRequest!;

                // One automatic escalation per step. A second timeout is only logged.
                if (step.Comments?.Contains(Limits.EscalationMarker) == true)
                {
                    logger.LogWarning("Step {StepId} of {Number} is overdue again after escalation. Manual follow-up needed.",
                        step.Id, request.RequestNumber);
                    step.DueAt = now.AddHours(Limits.ApprovalStepDueHours);   // stop re-logging every run
                    continue;
                }

                var original = await employees.GetByIdAsync(step.ApproverId, ct);
                var target = await FindEscalationTargetAsync(original, request, ct);

                if (original is null || target is null)
                {
                    logger.LogWarning("No escalation target for step {StepId} of {Number}.", step.Id, request.RequestNumber);
                    step.Comments = $"{Limits.EscalationMarker}: no escalation target found.";
                    step.DueAt = now.AddHours(Limits.ApprovalStepDueHours);
                    continue;
                }

                step.DelegatedToId = target.Id;
                step.Comments = $"{Limits.EscalationMarker} after {Limits.ApprovalStepDueHours}h: reassigned to {target.FullName}.";
                step.DueAt = now.AddHours(Limits.ApprovalStepDueHours);
                escalated++;

                // Remember who to tell, but only notify after the save succeeds.
                _pending.Add((target, original, request));
            }

            if (overdue.Count == 0) return 0;

            try
            {
                await approvals.SaveChangesAsync(ct);
            }
            catch (Exception ex)
            {
                // Another instance or an approver got there first. The next run will pick up what's left.
                logger.LogWarning(ex, "Escalation save failed; it will be retried on the next run.");
                _pending.Clear();
                return 0;
            }

            foreach (var (newApprover, original, request) in _pending)
            {
                try { await notifications.StepEscalatedAsync(newApprover, original, request, ct); }
                catch (Exception ex) { logger.LogError(ex, "Escalation notification failed for {Number}.", request.RequestNumber); }
            }
            _pending.Clear();

            return escalated;
        }

        private readonly List<(Employee NewApprover, Employee Original, TravelRequest Request)> _pending = new();

        // Walk up the approver's own management line until we find someone eligible.
        private async Task<Employee?> FindEscalationTargetAsync(Employee? original, TravelRequest request, CancellationToken ct)
        {
            var inChain = request.ApprovalSteps.Select(s => s.ApproverId).ToHashSet();
            var current = original;

            for (var hops = 0; hops < 5 && current?.ManagerId is not null; hops++)
            {
                var candidate = await employees.GetByIdAsync(current.ManagerId.Value, ct);
                if (candidate is null || !candidate.IsActive) return null;

                if (candidate.Id != request.EmployeeId && !inChain.Contains(candidate.Id))
                    return candidate;

                current = candidate;   // not eligible, try one level higher
            }
            return null;
        }
    }
}
