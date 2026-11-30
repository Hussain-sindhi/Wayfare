using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class ApprovalService(
                                ITravelRequestRepository requests,
                                IApprovalRepository approvals,
                                IEmployeeRepository employees,
                                IPolicyService policyService,
                                INotificationService notifications,
                                IValidator<ApprovalDecideDto> decideValidator,
                                TimeProvider time) : IApprovalService
    {

        // --------------------------- submit --------------------------------- 

        public async Task<TravelRequestDto> SubmitAsync(int employeeId, int requestId, CancellationToken ct = default)
        {
            var request = await requests.GetByIdAsync(requestId, ct)
                ?? throw new NotFoundException($"Travel request {requestId} was not found.");

            if (request.EmployeeId != employeeId)
                throw new ForbiddenException("Only the owner can submit a travel request.");
            if (request.Status != RequestStatus.Draft)
                throw new BusinessRuleException($"Only Draft requests can be submitted. This request is {request.Status}.");
            if (request.Segments.Count == 0)
                throw new BusinessRuleException("Add at least one itinerary segment before submitting.");
            if (request.Currency != Limits.BaseCurrency)
                throw new BusinessRuleException(
                    $"Only {Limits.BaseCurrency} requests can be submitted until multi-currency support is added.");

            var now = time.GetUtcNow().UtcDateTime;
            if (request.StartDate.Date < now.Date)
                throw new BusinessRuleException("The trip start date is in the past.");

            var employee = await employees.GetWithDepartmentAsync(employeeId, ct)
                ?? throw new NotFoundException("Employee record not found.");
            if (employee.ManagerId is null)
                throw new BusinessRuleException("You have no manager assigned, so approval cannot be routed. Contact an administrator.");

            var policy = await policyService.GetPolicyForAsync(employee, ct);
            var evaluation = policyService.EvaluateTravelRequest(request, policy);
            request.HasPolicyViolation = evaluation.HasViolation;
            request.ViolationNotes = Truncate(evaluation.Notes, 2000);

            var chain = await BuildChainAsync(employee, request, policy, evaluation.HasViolation, ct);

            var sequence = 1;
            foreach (var link in chain)
            {
                request.ApprovalSteps.Add(new ApprovalStep
                {
                    Sequence = sequence,
                    Role = link.Role,
                    ApproverId = link.ApproverId,
                    Decision = ApprovalDecision.Pending,
                    DueAt = sequence == 1 ? now.AddHours(Limits.ApprovalStepDueHours) : null   // later tiers start when reached
                });
                sequence++;
            }

            request.Status = RequestStatus.InApproval;
            await requests.SaveChangesAsync(ct);

            // Reload so approver names are filled in the response.
            var saved = await requests.GetByIdAsync(requestId, ct) ?? request;

            var first = saved.ApprovalSteps.OrderBy(s => s.Sequence).First();
            await NotifyApproverAsync(first, saved, ct);
            return saved.ToDto();
        }

        private async Task<List<(int ApproverId, ApproverRole Role)>> BuildChainAsync(
            Employee employee, TravelRequest request, TravelPolicy policy, bool hasViolation, CancellationToken ct)
        {
            var chain = new List<(int ApproverId, ApproverRole Role)>
        {
            (employee.ManagerId!.Value, ApproverRole.Manager)       // Tier 1: always the direct manager
        };

            // Nobody approves their own request, and nobody appears twice.
            bool CanAdd(int id) => id != employee.Id && chain.All(c => c.ApproverId != id);

            // Tier 2: department head
            if (request.EstimatedCost > policy.ManagerOnlyLimit || hasViolation)
            {
                var headId = employee.Department?.HeadEmployeeId
                    ?? throw new BusinessRuleException(
                        "This request needs department head approval, but your department has no head assigned.");
                if (CanAdd(headId))
                    chain.Add((headId, ApproverRole.DepartmentHead));
            }

            // Tier 3: the final approver is an Admin, resolved by role
            if (request.EstimatedCost > policy.ExecutiveApprovalAbove)
            {
                var finalApprover = await employees.GetFirstActiveInRoleAsync(Roles.Admin, ct)
                    ?? throw new BusinessRuleException(
                        "This request needs final approval, but no active admin exists.");
                if (CanAdd(finalApprover.Id))
                    chain.Add((finalApprover.Id, ApproverRole.Executive));
            }

            return chain;
        }


        // ---------------------------- cancel -------------------------------- 

        public async Task<TravelRequestDto> CancelAsync(int employeeId, int requestId, CancellationToken ct = default)
        {
            var request = await requests.GetByIdAsync(requestId, ct)
                ?? throw new NotFoundException($"Travel request {requestId} was not found.");

            if (request.EmployeeId != employeeId)
                throw new ForbiddenException("Only the owner can cancel a travel request.");
            if (request.Status is not (RequestStatus.Draft or RequestStatus.InApproval or RequestStatus.Approved))
                throw new BusinessRuleException($"A request that is {request.Status} cannot be cancelled.");

            request.Status = RequestStatus.Cancelled;
            foreach (var step in request.ApprovalSteps.Where(s => s.Decision == ApprovalDecision.Pending))
                step.Decision = ApprovalDecision.Skipped;

            await requests.SaveChangesAsync(ct);
            return request.ToDto();
        }


        // --------------------------- decide --------------------------------- 

        public async Task<ApprovalDecisionResultDto> DecideAsync(
            int employeeId, int stepId, ApprovalDecideDto dto, CancellationToken ct = default)
        {
            await decideValidator.ValidateAndThrowAsync(dto, ct);

            var step = await approvals.GetStepForDecisionAsync(stepId, ct)
                ?? throw new NotFoundException($"Approval step {stepId} was not found.");
            var request = step.TravelRequest
                ?? throw new BusinessRuleException("This approval step does not belong to a travel request.");

            if (step.ApproverId != employeeId && step.DelegatedToId != employeeId)
                throw new ForbiddenException("You are not the assigned approver (or delegate) for this step.");
            if (step.Decision != ApprovalDecision.Pending)
                throw new BusinessRuleException("This step has already been decided.");
            if (request.Status != RequestStatus.InApproval)
                throw new BusinessRuleException($"The request is {request.Status}, so it can no longer be decided.");

            var steps = request.ApprovalSteps;
            if (steps.Any(s => s.Sequence < step.Sequence && s.Decision != ApprovalDecision.Approved))
                throw new BusinessRuleException("An earlier approval tier must approve before this step can be decided.");

            var now = time.GetUtcNow().UtcDateTime;
            step.Decision = dto.Decision;
            step.Comments = dto.Comments?.Trim();
            step.DecidedAt = now;

            if (dto.Decision == ApprovalDecision.Rejected)
            {
                request.Status = RequestStatus.Rejected;
                foreach (var other in steps.Where(s => s.Decision == ApprovalDecision.Pending))
                    other.Decision = ApprovalDecision.Skipped;
            }
            else
            {
                var next = steps.Where(s => s.Decision == ApprovalDecision.Pending)
                                .OrderBy(s => s.Sequence)
                                .FirstOrDefault();
                if (next is null)
                    request.Status = RequestStatus.Approved;
                else
                    next.DueAt = now.AddHours(Limits.ApprovalStepDueHours);
            }

            await approvals.SaveChangesAsync(ct);

            // Notifications only after a successful save.
            if (request.Status is RequestStatus.Approved or RequestStatus.Rejected)
            {
                await NotifyRequesterAsync(request, step.Comments, ct);
            }
            else if (dto.Decision == ApprovalDecision.Approved)
            {
                var nextStep = steps.Where(s => s.Decision == ApprovalDecision.Pending)
                                    .OrderBy(s => s.Sequence).FirstOrDefault();
                if (nextStep is not null) await NotifyApproverAsync(nextStep, request, ct);
            }

            return new ApprovalDecisionResultDto
            {
                StepId = step.Id,
                Decision = step.Decision,
                TravelRequestId = request.Id,
                RequestNumber = request.RequestNumber,
                RequestStatus = request.Status
            };
        }


        // ------------------------- inbox ----------------------------------- 

        public async Task<List<PendingApprovalDto>> GetPendingAsync(int employeeId, CancellationToken ct = default)
        {
            var steps = await approvals.GetPendingForAsync(employeeId, ct);

            return steps.Select(s => new PendingApprovalDto
            {
                StepId = s.Id,
                Sequence = s.Sequence,
                Role = s.Role,
                DueAt = s.DueAt,
                ActingAsDelegate = s.ApproverId != employeeId,
                EmployeeName = s.TravelRequest!.Employee?.FullName ?? string.Empty,
                Request = s.TravelRequest!.ToDto()
            }).ToList();
        }


        // Notification problems must never fail an approval, so errors are swallowed here.
        private async Task NotifyApproverAsync(ApprovalStep step, TravelRequest request, CancellationToken ct)
        {
            try
            {
                var approver = await employees.GetByIdAsync(step.ApproverId, ct);
                if (approver is not null) await notifications.ApprovalRequestedAsync(approver, request, step, ct);
            }
            catch { /* logged inside the notification service when real email is added */ }
        }

        private async Task NotifyRequesterAsync(TravelRequest request, string? comments, CancellationToken ct)
        {
            try
            {
                var requester = await employees.GetByIdAsync(request.EmployeeId, ct);
                if (requester is not null) await notifications.RequestDecidedAsync(requester, request, comments, ct);
            }
            catch { }
        }

        private static string? Truncate(string? value, int max) =>
            value is null || value.Length <= max ? value : value[..max];
    }
}
