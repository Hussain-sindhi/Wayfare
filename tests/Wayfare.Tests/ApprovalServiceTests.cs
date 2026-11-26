using FluentValidation;
using Moq;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Business.Services;
using Wayfare.Business.Validators;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class ApprovalServiceTests
    {
        private const int EmployeeId = 4, ManagerId = 3, HeadId = 2, ExecId = 1, DepartmentId = 1;
        private static readonly DateTimeOffset Now = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

        private readonly Mock<ITravelRequestRepository> _requests = new();
        private readonly Mock<IApprovalRepository> _approvals = new();
        private readonly Mock<IEmployeeRepository> _employees = new();
        private readonly Mock<IPolicyService> _policy = new();
        private readonly Mock<INotificationService> _notifications = new();
        private readonly ApprovalService _sut;

        public ApprovalServiceTests()
        {
            _sut = new ApprovalService(
                _requests.Object,
                _approvals.Object,
                _employees.Object,
                _policy.Object,
                _notifications.Object,
                new ApprovalDecideValidator(),
                new FixedTimeProvider(Now));

            SetEmployee(managerId: ManagerId, headId: HeadId);

            _policy.Setup(p => p.GetPolicyForAsync(It.IsAny<Employee>(), It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new TravelPolicy { ManagerOnlyLimit = 35000, ExecutiveApprovalAbove = 125000 });
            _policy.Setup(p => p.EvaluateTravelRequest(It.IsAny<TravelRequest>(), It.IsAny<TravelPolicy>()))
                   .Returns(new PolicyEvaluation(Array.Empty<string>()));
            _employees.Setup(e => e.GetFirstActiveInRoleAsync(Roles.Executive, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee { Id = ExecId });
        }

        // ---------- helpers ----------

        private void SetEmployee(int? managerId, int? headId) =>
            _employees.Setup(e => e.GetWithDepartmentAsync(EmployeeId, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee
                      {
                          Id = EmployeeId,
                          Grade = "G2",
                          DepartmentId = DepartmentId,
                          ManagerId = managerId,
                          Department = new Department { Id = DepartmentId, HeadEmployeeId = headId }
                      });

        private TravelRequest Draft(decimal cost, int segmentCount = 1, RequestStatus status = RequestStatus.Draft)
        {
            var r = new TravelRequest
            {
                Id = 1,
                EmployeeId = EmployeeId,
                RequestNumber = "TR-2026-000001",
                Status = status,
                StartDate = new DateTime(2026, 12, 20),
                EndDate = new DateTime(2026, 12, 22),
                Currency = "INR",
                EstimatedCost = cost,
                RowVersion = new byte[8]
            };
            for (var i = 0; i < segmentCount; i++)
                r.Segments.Add(new ItinerarySegment { Mode = TravelMode.Cab, EstimatedCost = cost / Math.Max(1, segmentCount) });

            _requests.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(r);
            return r;
        }

        // Builds a request already InApproval with N tiers: Manager(3), DepartmentHead(2), Executive(1).
        private TravelRequest InApproval(int tiers = 3)
        {
            var r = new TravelRequest
            {
                Id = 1,
                EmployeeId = EmployeeId,
                RequestNumber = "TR-2026-000001",
                Status = RequestStatus.InApproval,
                RowVersion = new byte[8]
            };
            var specs = new[]
            {
                (Approver: ManagerId, Role: ApproverRole.Manager),
                (Approver: HeadId, Role: ApproverRole.DepartmentHead),
                (Approver: ExecId, Role: ApproverRole.Executive)
            };

            for (var i = 0; i < tiers; i++)
            {
                var step = new ApprovalStep
                {
                    Id = i + 1,
                    Sequence = i + 1,
                    Role = specs[i].Role,
                    ApproverId = specs[i].Approver,
                    Decision = ApprovalDecision.Pending,
                    TravelRequestId = 1,
                    TravelRequest = r
                };
                r.ApprovalSteps.Add(step);
                _approvals.Setup(a => a.GetStepForDecisionAsync(step.Id, It.IsAny<CancellationToken>())).ReturnsAsync(step);
            }
            return r;
        }

        private static ApprovalDecideDto Approve() => new() { Decision = ApprovalDecision.Approved };
        private static ApprovalDecideDto Reject(string? comments = "Not justified") =>
            new() { Decision = ApprovalDecision.Rejected, Comments = comments };

        // ========================= submit =============================

        [Fact]
        public async Task Submit_ByNonOwner_IsForbidden()
        {
            Draft(10000);
            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.SubmitAsync(99, 1, default));
        }

        [Fact]
        public async Task Submit_WhenNotDraft_IsRejected()
        {
            Draft(10000, status: RequestStatus.InApproval);
            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(EmployeeId, 1, default));
        }

        [Fact]
        public async Task Submit_WithoutSegments_IsRejected()
        {
            Draft(10000, segmentCount: 0);
            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(EmployeeId, 1, default));
        }

        [Fact]
        public async Task Submit_EmployeeWithoutManager_IsRejected()
        {
            Draft(10000);
            SetEmployee(managerId: null, headId: HeadId);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(EmployeeId, 1, default));
        }

        [Fact]
        public async Task Submit_PastStartDate_IsRejected()
        {
            var r = Draft(10000);
            r.StartDate = new DateTime(2026, 11, 20);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.SubmitAsync(EmployeeId, 1, default));
        }

        [Fact]
        public async Task Submit_LowCostNoViolation_CreatesManagerTierOnly()
        {
            var r = Draft(14500);

            await _sut.SubmitAsync(EmployeeId, 1, default);

            Assert.Equal(RequestStatus.InApproval, r.Status);
            Assert.False(r.HasPolicyViolation);
            var step = Assert.Single(r.ApprovalSteps);
            Assert.Equal(ApproverRole.Manager, step.Role);
            Assert.Equal(ManagerId, step.ApproverId);
            Assert.Equal(Now.UtcDateTime.AddHours(Limits.ApprovalStepDueHours), step.DueAt);
            _requests.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Submit_PolicyViolation_IsFlaggedAndAddsDepartmentHeadTier()
        {
            var r = Draft(14500);
            _policy.Setup(p => p.EvaluateTravelRequest(It.IsAny<TravelRequest>(), It.IsAny<TravelPolicy>()))
                   .Returns(new PolicyEvaluation(new[] { "Hotel too expensive" }));

            await _sut.SubmitAsync(EmployeeId, 1, default);

            Assert.True(r.HasPolicyViolation);
            Assert.Equal("Hotel too expensive", r.ViolationNotes);
            Assert.Equal(new[] { ApproverRole.Manager, ApproverRole.DepartmentHead },
                         r.ApprovalSteps.OrderBy(s => s.Sequence).Select(s => s.Role));
        }

        [Fact]
        public async Task Submit_CostAboveManagerLimit_AddsDepartmentHeadTier()
        {
            var r = Draft(40000);

            await _sut.SubmitAsync(EmployeeId, 1, default);

            Assert.Equal(2, r.ApprovalSteps.Count);
        }

        [Fact]
        public async Task Submit_CostAboveExecutiveLimit_AddsAllThreeTiersInOrder()
        {
            var r = Draft(150000);

            await _sut.SubmitAsync(EmployeeId, 1, default);

            var steps = r.ApprovalSteps.OrderBy(s => s.Sequence).ToList();
            Assert.Equal(new[] { ApproverRole.Manager, ApproverRole.DepartmentHead, ApproverRole.Executive },
                         steps.Select(s => s.Role));
            Assert.Equal(new[] { 1, 2, 3 }, steps.Select(s => s.Sequence));
            Assert.NotNull(steps[0].DueAt);
            Assert.Null(steps[1].DueAt);   // starts only when tier 1 approves
        }

        [Fact]
        public async Task Submit_HeadSameAsManager_DoesNotAddDuplicateTier()
        {
            var r = Draft(40000);
            SetEmployee(managerId: ManagerId, headId: ManagerId);

            await _sut.SubmitAsync(EmployeeId, 1, default);

            Assert.Single(r.ApprovalSteps);
        }

        // ========================= decide =============================

        [Fact]
        public async Task Decide_Tier2BeforeTier1_IsRejected()
        {
            InApproval();

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DecideAsync(HeadId, 2, Approve(), default));
            _approvals.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Decide_ByWrongUser_IsForbidden()
        {
            InApproval();

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.DecideAsync(99, 1, Approve(), default));
            _approvals.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Decide_ByDelegate_IsAllowed()
        {
            var r = InApproval(tiers: 1);
            r.ApprovalSteps.Single().DelegatedToId = 77;

            var result = await _sut.DecideAsync(77, 1, Approve(), default);

            Assert.Equal(ApprovalDecision.Approved, result.Decision);
        }

        [Fact]
        public async Task Decide_AlreadyDecidedStep_IsRejected()
        {
            InApproval(tiers: 1);
            await _sut.DecideAsync(ManagerId, 1, Approve(), default);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DecideAsync(ManagerId, 1, Approve(), default));
        }

        [Fact]
        public async Task Decide_Tier1Approval_ActivatesNextTierAndKeepsRequestInApproval()
        {
            var r = InApproval();

            var result = await _sut.DecideAsync(ManagerId, 1, Approve(), default);

            Assert.Equal(RequestStatus.InApproval, result.RequestStatus);
            var tier2 = r.ApprovalSteps.Single(s => s.Sequence == 2);
            Assert.Equal(Now.UtcDateTime.AddHours(Limits.ApprovalStepDueHours), tier2.DueAt);
        }

        [Fact]
        public async Task Decide_FinalApproval_SetsRequestApproved()
        {
            var r = InApproval(tiers: 2);

            await _sut.DecideAsync(ManagerId, 1, Approve(), default);
            var result = await _sut.DecideAsync(HeadId, 2, Approve(), default);

            Assert.Equal(RequestStatus.Approved, result.RequestStatus);
            Assert.Equal(RequestStatus.Approved, r.Status);
        }

        [Fact]
        public async Task Decide_Rejection_RejectsRequestAndSkipsRemainingSteps()
        {
            var r = InApproval();

            var result = await _sut.DecideAsync(ManagerId, 1, Reject(), default);

            Assert.Equal(RequestStatus.Rejected, result.RequestStatus);
            Assert.Equal(ApprovalDecision.Rejected, r.ApprovalSteps.Single(s => s.Sequence == 1).Decision);
            Assert.All(r.ApprovalSteps.Where(s => s.Sequence > 1), s => Assert.Equal(ApprovalDecision.Skipped, s.Decision));
        }

        [Fact]
        public async Task Decide_RejectWithoutComments_FailsValidation()
        {
            InApproval();

            await Assert.ThrowsAsync<ValidationException>(() => _sut.DecideAsync(ManagerId, 1, Reject(comments: null), default));
        }

        [Fact]
        public async Task Decide_InvalidDecisionValue_FailsValidation()
        {
            InApproval();
            var dto = new ApprovalDecideDto { Decision = ApprovalDecision.Pending };

            await Assert.ThrowsAsync<ValidationException>(() => _sut.DecideAsync(ManagerId, 1, dto, default));
        }

        // ========================= cancel =============================

        [Fact]
        public async Task Cancel_InApproval_SkipsPendingSteps()
        {
            var r = InApproval();
            _requests.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(r);

            await _sut.CancelAsync(EmployeeId, 1, default);

            Assert.Equal(RequestStatus.Cancelled, r.Status);
            Assert.All(r.ApprovalSteps, s => Assert.Equal(ApprovalDecision.Skipped, s.Decision));
        }

        [Fact]
        public async Task Cancel_ByNonOwner_IsForbidden()
        {
            var r = InApproval();
            _requests.Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(r);

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.CancelAsync(99, 1, default));
        }

        // ========================= notifications =============================

        [Fact]
        public async Task Submit_NotifiesFirstApprover()
        {
            Draft(14500);
            _employees.Setup(e => e.GetByIdAsync(ManagerId, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee { Id = ManagerId, Email = "manager@wayfare.local" });

            await _sut.SubmitAsync(EmployeeId, 1, default);

            _notifications.Verify(n => n.ApprovalRequestedAsync(
                It.Is<Employee>(e => e.Id == ManagerId), It.IsAny<TravelRequest>(),
                It.IsAny<ApprovalStep>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Decide_FinalApproval_NotifiesRequester()
        {
            InApproval(tiers: 1);
            _employees.Setup(e => e.GetByIdAsync(EmployeeId, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee { Id = EmployeeId, Email = "employee@wayfare.local" });

            await _sut.DecideAsync(ManagerId, 1, Approve(), default);

            _notifications.Verify(n => n.RequestDecidedAsync(
                It.Is<Employee>(e => e.Id == EmployeeId), It.IsAny<TravelRequest>(),
                It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Decide_NotificationFailure_DoesNotFailTheApproval()
        {
            InApproval(tiers: 1);
            _employees.Setup(e => e.GetByIdAsync(EmployeeId, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee { Id = EmployeeId });
            _notifications.Setup(n => n.RequestDecidedAsync(
                    It.IsAny<Employee>(), It.IsAny<TravelRequest>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                          .ThrowsAsync(new InvalidOperationException("SMTP down"));

            var result = await _sut.DecideAsync(ManagerId, 1, Approve(), default);

            Assert.Equal(RequestStatus.Approved, result.RequestStatus);
        }
    }
}