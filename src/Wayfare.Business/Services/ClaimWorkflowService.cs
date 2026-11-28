using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Business.Services
{
    public class ClaimWorkflowService(
     IExpenseClaimRepository claims,
     IEmployeeRepository employees,
     IPolicyService policyService,
     INotificationService notifications,
     IValidator<ApprovalDecideDto> decideValidator,
     IValidator<PayClaimDto> payValidator,
     TimeProvider time) : IClaimWorkflowService
    {
        // -------------------------- submit ---------------------------------- 

        public async Task<ExpenseClaimDto> SubmitAsync(int employeeId, int claimId, CancellationToken ct = default)
        {
            var claim = await claims.GetByIdAsync(claimId, ct)
                ?? throw new NotFoundException($"Expense claim {claimId} was not found.");

            if (claim.EmployeeId != employeeId)
                throw new ForbiddenException("Only the owner can submit an expense claim.");
            if (claim.Status != ClaimStatus.Draft)
                throw new BusinessRuleException($"Only Draft claims can be submitted. This claim is {claim.Status}.");
            if (claim.Items.Count == 0)
                throw new BusinessRuleException("Add at least one expense item before submitting.");

            var missingReceipts = claim.Items.Count(i =>
                i.AmountInBase > Limits.ReceiptRequiredAboveBase && string.IsNullOrEmpty(i.ReceiptPath));
            if (missingReceipts > 0)
                throw new BusinessRuleException(
                    $"{missingReceipts} item(s) above {Limits.ReceiptRequiredAboveBase:0} {Limits.BaseCurrency} need a receipt.");

            var employee = await employees.GetWithDepartmentAsync(employeeId, ct)
                ?? throw new NotFoundException("Employee record not found.");
            if (employee.ManagerId is null)
                throw new BusinessRuleException("You have no manager assigned, so approval cannot be routed. Contact an administrator.");

            // Final policy check at submit time, so nothing stale slips through.
            var policy = await policyService.GetPolicyForAsync(employee, ct);
            var flagged = policyService.FlagExpenseItems(claim.Items, policy);
            claim.TotalAmount = claim.Items.Sum(i => i.AmountInBase);

            var chain = new List<(int ApproverId, ApproverRole Role)>
        {
            (employee.ManagerId.Value, ApproverRole.Manager)
        };

            if (flagged > 0)
            {
                var headId = employee.Department?.HeadEmployeeId
                    ?? throw new BusinessRuleException(
                        "Some items break policy and need department head approval, but your department has no head assigned.");
                if (headId != employee.Id && chain.All(c => c.ApproverId != headId))
                    chain.Add((headId, ApproverRole.DepartmentHead));
            }

            var now = time.GetUtcNow().UtcDateTime;
            var sequence = 1;
            foreach (var link in chain)
            {
                claim.ApprovalSteps.Add(new ApprovalStep
                {
                    Sequence = sequence,
                    Role = link.Role,
                    ApproverId = link.ApproverId,
                    Decision = ApprovalDecision.Pending,
                    DueAt = sequence == 1 ? now.AddHours(Limits.ApprovalStepDueHours) : null
                });
                sequence++;
            }

            claim.Status = ClaimStatus.InApproval;
            await claims.SaveChangesAsync(ct);

            var saved = await claims.GetByIdAsync(claimId, ct) ?? claim;
            var first = saved.ApprovalSteps.OrderBy(s => s.Sequence).First();
            await NotifyAsync(first.ApproverId, saved, "needs your approval.", ct);
            return saved.ToDto();
        }

        // --------------------------- manager / department head ---------------------------------

        public async Task<ClaimDecisionResultDto> DecideStepAsync(
            int employeeId, int stepId, ApprovalDecideDto dto, CancellationToken ct = default)
        {
            await decideValidator.ValidateAndThrowAsync(dto, ct);

            var step = await claims.GetStepForDecisionAsync(stepId, ct)
                ?? throw new NotFoundException($"Approval step {stepId} was not found.");
            var claim = step.ExpenseClaim
                ?? throw new BusinessRuleException("This approval step does not belong to an expense claim.");

            if (step.ApproverId != employeeId && step.DelegatedToId != employeeId)
                throw new ForbiddenException("You are not the assigned approver (or delegate) for this step.");
            if (step.Decision != ApprovalDecision.Pending)
                throw new BusinessRuleException("This step has already been decided.");
            if (claim.Status != ClaimStatus.InApproval)
                throw new BusinessRuleException($"The claim is {claim.Status}, so it can no longer be decided.");

            var steps = claim.ApprovalSteps;
            if (steps.Any(s => s.Sequence < step.Sequence && s.Decision != ApprovalDecision.Approved))
                throw new BusinessRuleException("An earlier approval tier must approve before this step can be decided.");

            var now = time.GetUtcNow().UtcDateTime;
            step.Decision = dto.Decision;
            step.Comments = dto.Comments?.Trim();
            step.DecidedAt = now;

            ApprovalStep? next = null;
            if (dto.Decision == ApprovalDecision.Rejected)
            {
                claim.Status = ClaimStatus.Rejected;
                foreach (var other in steps.Where(s => s.Decision == ApprovalDecision.Pending))
                    other.Decision = ApprovalDecision.Skipped;
            }
            else
            {
                next = steps.Where(s => s.Decision == ApprovalDecision.Pending)
                            .OrderBy(s => s.Sequence).FirstOrDefault();
                if (next is null)
                    claim.Status = ClaimStatus.FinanceReview;
                else
                    next.DueAt = now.AddHours(Limits.ApprovalStepDueHours);
            }

            // A concurrent decision touches the same rows => DbUpdateConcurrencyException => HTTP 409.
            await claims.SaveChangesAsync(ct);

            if (claim.Status == ClaimStatus.Rejected)
                await NotifyAsync(claim.EmployeeId, claim, $"was rejected. {step.Comments}", ct);
            else if (claim.Status == ClaimStatus.FinanceReview)
                await NotifyAsync(claim.EmployeeId, claim, "was approved and is now with Finance for review.", ct);
            else if (next is not null)
                await NotifyAsync(next.ApproverId, claim, "needs your approval.", ct);

            return new ClaimDecisionResultDto
            {
                StepId = step.Id,
                Decision = step.Decision,
                ClaimId = claim.Id,
                ClaimNumber = claim.ClaimNumber,
                ClaimStatus = claim.Status
            };
        }

        public async Task<List<PendingClaimApprovalDto>> GetPendingAsync(int employeeId, CancellationToken ct = default)
        {
            var steps = await claims.GetPendingStepsForAsync(employeeId, ct);

            return steps.Select(s => new PendingClaimApprovalDto
            {
                StepId = s.Id,
                Sequence = s.Sequence,
                Role = s.Role,
                DueAt = s.DueAt,
                ActingAsDelegate = s.ApproverId != employeeId,
                EmployeeName = s.ExpenseClaim!.Employee?.FullName ?? string.Empty,
                Claim = s.ExpenseClaim!.ToDto()
            }).ToList();
        }

        // -------------------------- finance ---------------------------------- 

        public async Task<PagedResult<ExpenseClaimDto>> GetFinanceQueueAsync(ExpenseClaimQuery query, CancellationToken ct = default)
        {
            var status = query.Status ?? ClaimStatus.FinanceReview;
            if (status is not (ClaimStatus.FinanceReview or ClaimStatus.Approved))
                throw new BusinessRuleException("The finance queue only lists claims in FinanceReview or Approved.");

            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, Limits.MaxPageSize);

            var (items, total) = await claims.GetByStatusAsync(status, page, pageSize, ct);

            return new PagedResult<ExpenseClaimDto>
            {
                Items = items.Select(c => c.ToDto()).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<ExpenseClaimDto> FinanceDecideAsync(
            int financeEmployeeId, int claimId, ApprovalDecideDto dto, CancellationToken ct = default)
        {
            await decideValidator.ValidateAndThrowAsync(dto, ct);

            var claim = await claims.GetByIdAsync(claimId, ct)
                ?? throw new NotFoundException($"Expense claim {claimId} was not found.");

            if (claim.EmployeeId == financeEmployeeId)
                throw new ForbiddenException("You cannot review your own expense claim.");
            if (claim.Status != ClaimStatus.FinanceReview)
                throw new BusinessRuleException($"Only claims in FinanceReview can be decided. This claim is {claim.Status}.");

            // Finance's decision is kept as its own step, so comments and history are preserved.
            var sequence = claim.ApprovalSteps.Select(s => s.Sequence).DefaultIfEmpty(0).Max() + 1;
            claim.ApprovalSteps.Add(new ApprovalStep
            {
                Sequence = sequence,
                Role = ApproverRole.Finance,
                ApproverId = financeEmployeeId,
                Decision = dto.Decision,
                Comments = dto.Comments?.Trim(),
                DecidedAt = time.GetUtcNow().UtcDateTime
            });
            claim.Status = dto.Decision == ApprovalDecision.Approved ? ClaimStatus.Approved : ClaimStatus.Rejected;

            await claims.SaveChangesAsync(ct);

            await NotifyAsync(claim.EmployeeId, claim,
                claim.Status == ClaimStatus.Approved
                    ? "was approved by Finance and will be paid."
                    : $"was rejected by Finance. {dto.Comments}", ct);

            var saved = await claims.GetByIdAsync(claimId, ct) ?? claim;
            return saved.ToDto();
        }

        public async Task<ExpenseClaimDto> PayAsync(
            int financeEmployeeId, int claimId, PayClaimDto dto, CancellationToken ct = default)
        {
            await payValidator.ValidateAndThrowAsync(dto, ct);

            var claim = await claims.GetByIdAsync(claimId, ct)
                ?? throw new NotFoundException($"Expense claim {claimId} was not found.");

            if (claim.EmployeeId == financeEmployeeId)
                throw new ForbiddenException("You cannot pay out your own expense claim.");
            if (claim.Status != ClaimStatus.Approved)
                throw new BusinessRuleException($"Only Approved claims can be paid. This claim is {claim.Status}.");

            claim.PaymentReference = dto.PaymentReference.Trim();
            claim.PaidAt = time.GetUtcNow().UtcDateTime;
            claim.Status = ClaimStatus.Paid;

            // Two Finance users paying the same claim both change the same row => second one gets HTTP 409.
            await claims.SaveChangesAsync(ct);

            await NotifyAsync(claim.EmployeeId, claim, $"has been paid. Reference: {claim.PaymentReference}.", ct);
            return claim.ToDto();
        }

        // --------------------------- helpers --------------------------------- 

        // Notification problems must never fail a business operation.
        private async Task NotifyAsync(int recipientId, ExpenseClaim claim, string message, CancellationToken ct)
        {
            try
            {
                var recipient = await employees.GetByIdAsync(recipientId, ct);
                if (recipient is not null) await notifications.ClaimEventAsync(recipient, claim, message, ct);
            }
            catch { }
        }
    }
}
