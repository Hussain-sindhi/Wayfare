using FluentValidation;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Business.Services;
using Wayfare.Business.Validators;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Tests
{
    public class ClaimWorkflowServiceTests
    {
        private const int OwnerId = 4, ManagerId = 3, HeadId = 2, FinanceId = 5;
        private static readonly DateTimeOffset Now = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

        private readonly Mock<IExpenseClaimRepository> _claims = new();
        private readonly Mock<IEmployeeRepository> _employees = new();
        private readonly Mock<IPolicyRepository> _policyRepo = new();
        private readonly Mock<INotificationService> _notifications = new();
        private readonly ClaimWorkflowService _sut;

        public ClaimWorkflowServiceTests()
        {
            var time = new FixedTimeProvider(Now);
            _sut = new ClaimWorkflowService(
                _claims.Object, _employees.Object, new PolicyService(_policyRepo.Object, time),
                _notifications.Object, new ApprovalDecideValidator(), new PayClaimValidator(), time);

            SetEmployee(managerId: ManagerId, headId: HeadId);

            _policyRepo.Setup(p => p.GetCandidatesAsync(1, "G2", It.IsAny<CancellationToken>()))
                       .ReturnsAsync(new List<TravelPolicy>
                       {
                       new() { DepartmentId = null, Grade = "G2", MaxHotelPerNight = 4500, MaxMealPerDay = 1200, MaxLocalTransportPerDay = 1000 }
                       });
        }

        // ---------- helpers ----------

        private void SetEmployee(int? managerId, int? headId) =>
            _employees.Setup(e => e.GetWithDepartmentAsync(OwnerId, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee
                      {
                          Id = OwnerId,
                          Grade = "G2",
                          DepartmentId = 1,
                          ManagerId = managerId,
                          Department = new Department { Id = 1, HeadEmployeeId = headId }
                      });

        private static ExpenseItem Item(ExpenseCategory category, decimal amount, bool receipt = true) => new()
        {
            Category = category,
            Amount = amount,
            ExchangeRate = 1m,
            ExpenseDate = new DateTime(2026, 11, 22),
            ReceiptPath = receipt ? "claims/1/x.pdf" : null
        };

        private ExpenseClaim NewClaim(ClaimStatus status, decimal total = 12000m)
        {
            var claim = new ExpenseClaim
            {
                Id = 1,
                ClaimNumber = "EC-2026-000001",
                EmployeeId = OwnerId,
                Status = status,
                TotalAmount = total,
                AdvanceAdjusted = 5000m,
                RowVersion = new byte[8]
            };
            _claims.Setup(c => c.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(claim);
            return claim;
        }

        private ExpenseClaim Draft(params ExpenseItem[] items)
        {
            var claim = NewClaim(ClaimStatus.Draft, 0m);
            foreach (var item in items) claim.Items.Add(item);
            return claim;
        }

        // Claim already InApproval with Manager (step 1) and optionally DepartmentHead (step 2).
        private ExpenseClaim InApproval(int tiers = 2)
        {
            var claim = NewClaim(ClaimStatus.InApproval);
            var specs = new[] { (ManagerId, ApproverRole.Manager), (HeadId, ApproverRole.DepartmentHead) };

            for (var i = 0; i < tiers; i++)
            {
                var step = new ApprovalStep
                {
                    Id = i + 1,
                    Sequence = i + 1,
                    Role = specs[i].Item2,
                    ApproverId = specs[i].Item1,
                    Decision = ApprovalDecision.Pending,
                    ExpenseClaimId = 1,
                    ExpenseClaim = claim
                };
                claim.ApprovalSteps.Add(step);
                _claims.Setup(c => c.GetStepForDecisionAsync(step.Id, It.IsAny<CancellationToken>())).ReturnsAsync(step);
            }
            return claim;
        }

        private static ApprovalDecideDto Approve() => new() { Decision = ApprovalDecision.Approved };
        private static ApprovalDecideDto Reject(string? comments = "Not justified") =>
            new() { Decision = ApprovalDecision.Rejected, Comments = comments };

        // ====================================================== submit

        [Fact]
        public async Task Submit_ByNonOwner_IsForbidden()
        {
            Draft(Item(ExpenseCategory.Meals, 800));
            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.SubmitAsync(99, 1, default));
        }

        [Fact]
        public async Task Submit_WhenNotDraft_IsRejected()
        {
            var claim = Draft(Item(ExpenseCategory.Meals, 800));
            claim.Status = ClaimStatus.InApproval;

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(OwnerId, 1, default));
        }

        [Fact]
        public async Task Submit_WithoutItems_IsRejected()
        {
            Draft();
            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(OwnerId, 1, default));
        }

        [Fact]
        public async Task Submit_ItemAboveReceiptThresholdWithoutReceipt_IsRejected()
        {
            Draft(Item(ExpenseCategory.Meals, 800, receipt: false));
            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(OwnerId, 1, default));
        }

        [Fact]
        public async Task Submit_CleanClaim_CreatesManagerTierOnly()
        {
            var claim = Draft(Item(ExpenseCategory.Meals, 800));

            await _sut.SubmitAsync(OwnerId, 1, default);

            Assert.Equal(ClaimStatus.InApproval, claim.Status);
            Assert.Equal(800m, claim.TotalAmount);
            var step = Assert.Single(claim.ApprovalSteps);
            Assert.Equal(ApproverRole.Manager, step.Role);
            Assert.Equal(ManagerId, step.ApproverId);
            Assert.Equal((DateTime?)Now.UtcDateTime.AddHours(Limits.ApprovalStepDueHours), step.DueAt);
        }

        [Fact]
        public async Task Submit_ItemBreakingPolicy_AddsDepartmentHeadTier()
        {
            var claim = Draft(Item(ExpenseCategory.Meals, 1500));   // over the 1200 daily meal limit

            await _sut.SubmitAsync(OwnerId, 1, default);

            Assert.Equal(new[] { ApproverRole.Manager, ApproverRole.DepartmentHead },
                         claim.ApprovalSteps.OrderBy(s => s.Sequence).Select(s => s.Role));
            Assert.Null(claim.ApprovalSteps.Single(s => s.Sequence == 2).DueAt);   // starts when tier 1 approves
        }

        [Fact]
        public async Task Submit_EmployeeWithoutManager_IsRejected()
        {
            Draft(Item(ExpenseCategory.Meals, 800));
            SetEmployee(managerId: null, headId: HeadId);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(OwnerId, 1, default));
        }

        [Fact]
        public async Task Submit_ViolationButDepartmentHasNoHead_IsRejected()
        {
            Draft(Item(ExpenseCategory.Meals, 1500));
            SetEmployee(managerId: ManagerId, headId: null);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(OwnerId, 1, default));
        }

        // ======================= approver decisions =============================== 

        [Fact]
        public async Task Decide_FinalTierApproval_MovesClaimToFinanceReview()
        {
            InApproval(tiers: 1);

            var result = await _sut.DecideStepAsync(ManagerId, 1, Approve(), default);

            Assert.Equal(ClaimStatus.FinanceReview, result.ClaimStatus);
        }

        [Fact]
        public async Task Decide_Tier1Approval_ActivatesTier2AndKeepsClaimInApproval()
        {
            var claim = InApproval(tiers: 2);

            var result = await _sut.DecideStepAsync(ManagerId, 1, Approve(), default);

            Assert.Equal(ClaimStatus.InApproval, result.ClaimStatus);
            Assert.Equal((DateTime?)Now.UtcDateTime.AddHours(Limits.ApprovalStepDueHours),
                         claim.ApprovalSteps.Single(s => s.Sequence == 2).DueAt);
        }

        [Fact]
        public async Task Decide_Rejection_RejectsClaimAndSkipsRemainingSteps()
        {
            var claim = InApproval(tiers: 2);

            var result = await _sut.DecideStepAsync(ManagerId, 1, Reject(), default);

            Assert.Equal(ClaimStatus.Rejected, result.ClaimStatus);
            Assert.Equal(ApprovalDecision.Skipped, claim.ApprovalSteps.Single(s => s.Sequence == 2).Decision);
        }

        [Fact]
        public async Task Decide_ByWrongUser_IsForbidden()
        {
            InApproval();

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.DecideStepAsync(99, 1, Approve(), default));
            _claims.Verify(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Decide_Tier2BeforeTier1_IsRejected()
        {
            InApproval();

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DecideStepAsync(HeadId, 2, Approve(), default));
        }

        [Fact]
        public async Task Decide_RejectWithoutComments_FailsValidation()
        {
            InApproval();

            await Assert.ThrowsAsync<ValidationException>(() => _sut.DecideStepAsync(ManagerId, 1, Reject(null), default));
        }

        // ===================== finance decision ================================= 

        [Fact]
        public async Task FinanceDecide_Approve_SetsApprovedAndRecordsFinanceStep()
        {
            NewClaim(ClaimStatus.FinanceReview);

            var dto = await _sut.FinanceDecideAsync(FinanceId, 1, Approve(), default);

            Assert.Equal(ClaimStatus.Approved, dto.Status);
            var step = Assert.Single(dto.Approvals);
            Assert.Equal(ApproverRole.Finance, step.Role);
            Assert.Equal(FinanceId, step.ApproverId);
        }

        [Fact]
        public async Task FinanceDecide_Reject_RejectsClaimWithComments()
        {
            NewClaim(ClaimStatus.FinanceReview);

            var dto = await _sut.FinanceDecideAsync(FinanceId, 1, Reject("Duplicate receipt"), default);

            Assert.Equal(ClaimStatus.Rejected, dto.Status);
            Assert.Equal("Duplicate receipt", dto.Approvals.Single().Comments);
        }

        [Fact]
        public async Task FinanceDecide_WhenNotInFinanceReview_IsRejected()
        {
            NewClaim(ClaimStatus.InApproval);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.FinanceDecideAsync(FinanceId, 1, Approve(), default));
        }

        [Fact]
        public async Task FinanceDecide_OnOwnClaim_IsForbidden()
        {
            NewClaim(ClaimStatus.FinanceReview);

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.FinanceDecideAsync(OwnerId, 1, Approve(), default));
        }

        [Fact]
        public async Task FinanceDecide_RejectWithoutComments_FailsValidation()
        {
            NewClaim(ClaimStatus.FinanceReview);

            await Assert.ThrowsAsync<ValidationException>(() => _sut.FinanceDecideAsync(FinanceId, 1, Reject(null), default));
        }

        // ====================== payment ================================ 

        [Fact]
        public async Task Pay_ApprovedClaim_SetsPaidWithReferenceAndNetPayable()
        {
            NewClaim(ClaimStatus.Approved, total: 12000m);   // advance adjusted is 5000

            var dto = await _sut.PayAsync(FinanceId, 1, new PayClaimDto { PaymentReference = "NEFT-1" }, default);

            Assert.Equal(ClaimStatus.Paid, dto.Status);
            Assert.Equal("NEFT-1", dto.PaymentReference);
            Assert.Equal((DateTime?)Now.UtcDateTime, dto.PaidAt);
            Assert.Equal(7000m, dto.NetPayable);
        }

        [Fact]
        public async Task Pay_WhenNotApproved_IsRejected()
        {
            NewClaim(ClaimStatus.FinanceReview);

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.PayAsync(FinanceId, 1, new PayClaimDto { PaymentReference = "NEFT-1" }, default));
        }

        [Fact]
        public async Task Pay_WithoutReference_FailsValidation()
        {
            NewClaim(ClaimStatus.Approved);

            await Assert.ThrowsAsync<ValidationException>(
                () => _sut.PayAsync(FinanceId, 1, new PayClaimDto { PaymentReference = "" }, default));
        }

        [Fact]
        public async Task Pay_OwnClaim_IsForbidden()
        {
            NewClaim(ClaimStatus.Approved);

            await Assert.ThrowsAsync<ForbiddenException>(
                () => _sut.PayAsync(OwnerId, 1, new PayClaimDto { PaymentReference = "NEFT-1" }, default));
        }

        // ====================== finance queue ================================ 

        [Fact]
        public async Task FinanceQueue_RejectsStatusesOtherThanReviewAndApproved()
        {
            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.GetFinanceQueueAsync(new ExpenseClaimQuery { Status = ClaimStatus.Draft }, default));
        }

    }
}
