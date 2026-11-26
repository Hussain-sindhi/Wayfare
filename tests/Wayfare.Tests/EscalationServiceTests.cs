using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Wayfare.Business.Constants;
using Wayfare.Business.Interfaces;
using Wayfare.Business.Services;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class EscalationServiceTests
    {
        private const int RequesterId = 4, ManagerId = 3, HeadId = 2, ExecId = 1;
        private static readonly DateTimeOffset Now = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

        private readonly Mock<IApprovalRepository> _approvals = new();
        private readonly Mock<IEmployeeRepository> _employees = new();
        private readonly Mock<INotificationService> _notifications = new();
        private readonly EscalationService _sut;

        public EscalationServiceTests()
        {
            _sut = new EscalationService(
                _approvals.Object, _employees.Object, _notifications.Object,
                new FixedTimeProvider(Now), NullLogger<EscalationService>.Instance);

            Person(RequesterId, "Evan", managerId: ManagerId);
            Person(ManagerId, "Maya", managerId: HeadId);
            Person(HeadId, "Hari", managerId: ExecId);
            Person(ExecId, "Elena", managerId: null);
        }

        private void Person(int id, string name, int? managerId, bool active = true) =>
            _employees.Setup(e => e.GetByIdAsync(id, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee { Id = id, FullName = name, Email = name + "@x", ManagerId = managerId, IsActive = active });

        // One overdue Tier-1 step approved by `approverId`. Chain = just that step unless others are added.
        private ApprovalStep Overdue(int approverId, string? comments = null, params int[] otherApprovers)
        {
            var request = new TravelRequest
            {
                Id = 1,
                EmployeeId = RequesterId,
                RequestNumber = "TR-2026-000001",
                Status = RequestStatus.InApproval
            };
            var step = new ApprovalStep
            {
                Id = 1,
                Sequence = 1,
                ApproverId = approverId,
                Decision = ApprovalDecision.Pending,
                DueAt = Now.UtcDateTime.AddHours(-1),
                Comments = comments,
                TravelRequest = request
            };
            request.ApprovalSteps.Add(step);
            var seq = 2;
            foreach (var other in otherApprovers)
                request.ApprovalSteps.Add(new ApprovalStep { Id = seq, Sequence = seq++, ApproverId = other });

            _approvals.Setup(a => a.GetOverdueStepsAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new List<ApprovalStep> { step });
            return step;
        }

        [Fact]
        public async Task Overdue_ReassignsToApproversManager_AndNotifies()
        {
            var step = Overdue(ManagerId);

            var count = await _sut.EscalateOverdueStepsAsync(default);

            Assert.Equal(1, count);
            Assert.Equal(HeadId, step.DelegatedToId);
            Assert.Contains(Limits.EscalationMarker, step.Comments);
            Assert.Equal(Now.UtcDateTime.AddHours(Limits.ApprovalStepDueHours), step.DueAt);
            _approvals.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _notifications.Verify(n => n.StepEscalatedAsync(
                It.Is<Employee>(e => e.Id == HeadId), It.Is<Employee>(e => e.Id == ManagerId),
                It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Overdue_ManagerIsTheRequester_SkipsUpToNextLevel()
        {
            // The approver's manager is the requester, so the next eligible person is two levels up.
            Person(HeadId, "Hari", managerId: RequesterId);
            Person(RequesterId, "Evan", managerId: ExecId);
            var step = Overdue(HeadId);

            await _sut.EscalateOverdueStepsAsync(default);

            Assert.Equal(ExecId, step.DelegatedToId);
        }

        [Fact]
        public async Task Overdue_ManagerAlreadyInChain_IsSkipped()
        {
            // Head (2) is already a later tier, so escalation from Manager (3) must go to the executive.
            var step = Overdue(ManagerId, null, HeadId);
            Person(ManagerId, "Maya", managerId: HeadId);
            Person(HeadId, "Hari", managerId: ExecId);

            await _sut.EscalateOverdueStepsAsync(default);

            Assert.Equal(ExecId, step.DelegatedToId);
        }

        [Fact]
        public async Task Overdue_NoManagerAvailable_LeavesApproverInPlace()
        {
            var step = Overdue(ExecId);   // top of the hierarchy

            var count = await _sut.EscalateOverdueStepsAsync(default);

            Assert.Equal(0, count);
            Assert.Null(step.DelegatedToId);
            Assert.Contains(Limits.EscalationMarker, step.Comments);
            _notifications.Verify(n => n.StepEscalatedAsync(
                It.IsAny<Employee>(), It.IsAny<Employee>(), It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Overdue_AlreadyEscalatedOnce_IsNotEscalatedAgain()
        {
            var step = Overdue(ManagerId, comments: $"{Limits.EscalationMarker} after 48h: reassigned to Hari.");
            step.DelegatedToId = HeadId;

            var count = await _sut.EscalateOverdueStepsAsync(default);

            Assert.Equal(0, count);
            Assert.Equal(HeadId, step.DelegatedToId);   // unchanged
            _notifications.Verify(n => n.StepEscalatedAsync(
                It.IsAny<Employee>(), It.IsAny<Employee>(), It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task NothingOverdue_DoesNothing()
        {
            _approvals.Setup(a => a.GetOverdueStepsAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new List<ApprovalStep>());

            var count = await _sut.EscalateOverdueStepsAsync(default);

            Assert.Equal(0, count);
            _approvals.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task SaveFails_NoNotificationsAreSent()
        {
            Overdue(ManagerId);
            _approvals.Setup(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()))
                      .ThrowsAsync(new InvalidOperationException("concurrency"));

            var count = await _sut.EscalateOverdueStepsAsync(default);

            Assert.Equal(0, count);
            _notifications.Verify(n => n.StepEscalatedAsync(
                It.IsAny<Employee>(), It.IsAny<Employee>(), It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}