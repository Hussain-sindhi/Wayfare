using System;
using System.Collections.Generic;
using System.Text;
using Moq;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Services;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class ReportServiceTests
    {
        private static readonly DateTimeOffset Now = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

        private readonly Mock<IReportRepository> _reports = new();
        private readonly Mock<IEmployeeRepository> _employees = new();
        private readonly ReportService _sut;

        public ReportServiceTests()
        {
            _sut = new ReportService(_reports.Object, _employees.Object, new FixedTimeProvider(Now));

            _reports.Setup(r => r.GetDepartmentSpendAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new List<DepartmentSpendRow>());
        }

        [Fact]
        public async Task Spend_Finance_SeesAllDepartments()
        {
            await _sut.GetSpendByDepartmentAsync(1, true, new ReportQuery(), default);

            _reports.Verify(r => r.GetDepartmentSpendAsync(null, null, null, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Spend_DepartmentHead_IsLimitedToOwnDepartment()
        {
            _employees.Setup(e => e.GetDepartmentIdHeadedByAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(7);

            await _sut.GetSpendByDepartmentAsync(5, false, new ReportQuery(), default);

            _reports.Verify(r => r.GetDepartmentSpendAsync(null, null, 7, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Spend_DepartmentHeadAskingForAnotherDepartment_IsForbidden()
        {
            _employees.Setup(e => e.GetDepartmentIdHeadedByAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(7);

            await Assert.ThrowsAsync<ForbiddenException>(
                () => _sut.GetSpendByDepartmentAsync(5, false, new ReportQuery { DepartmentId = 8 }, default));
        }

        [Fact]
        public async Task Spend_PersonWhoHeadsNothing_IsForbidden()
        {
            await Assert.ThrowsAsync<ForbiddenException>(
                () => _sut.GetSpendByDepartmentAsync(5, false, new ReportQuery(), default));
        }

        [Fact]
        public async Task Spend_ComputesBudgetUsedPercentAndTotals()
        {
            _reports.Setup(r => r.GetDepartmentSpendAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new List<DepartmentSpendRow>
                    {
                    new(1, "Engineering", "ENG-100", 1_000_000m, 2, 50_000m, 250_000m, 100_000m),
                    new(2, "Finance", "FIN-200", 0m, 0, 0m, 10_000m, 0m)
                    });

            var report = await _sut.GetSpendByDepartmentAsync(1, true, new ReportQuery(), default);

            Assert.Equal(25.0m, report.Items[0].BudgetUsedPercent);
            Assert.Equal(0m, report.Items[1].BudgetUsedPercent);   // zero budget never divides
            Assert.Equal(260_000m, report.TotalClaimed);
            Assert.Equal(100_000m, report.TotalPaid);
        }

        [Fact]
        public async Task Spend_FromAfterTo_IsRejected()
        {
            var query = new ReportQuery { From = new DateTime(2030, 1, 1), To = new DateTime(2029, 1, 1) };

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.GetSpendByDepartmentAsync(1, true, query, default));
        }

        [Fact]
        public async Task Violations_TopIsClampedToTheMaximum()
        {
            _reports.Setup(r => r.GetTripViolationsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new List<TripViolationRow>());
            _reports.Setup(r => r.GetClaimViolationsAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new List<ClaimViolationRow>());

            await _sut.GetPolicyViolationsAsync(1, true, new ReportQuery { Top = 9999 }, default);

            _reports.Verify(r => r.GetTripViolationsAsync(null, null, null, Limits.MaxReportRows, It.IsAny<CancellationToken>()), Times.Once);
            _reports.Verify(r => r.GetClaimViolationsAsync(null, null, null, Limits.MaxReportRows, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task PendingReimbursements_ComputesNetPayableDaysWaitingAndTotals()
        {
            _reports.Setup(r => r.GetPendingReimbursementsAsync(It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new List<PendingReimbursementRow>
                    {
                    new(1, "EC-1", "A", "Eng", 12000m, 5000m, ClaimStatus.FinanceReview, Now.UtcDateTime.AddDays(-3)),
                    new(2, "EC-2", "B", "Eng", 3000m, 0m, ClaimStatus.Approved, Now.UtcDateTime)
                    });

            var report = await _sut.GetPendingReimbursementsAsync(default);

            Assert.Equal(7000m, report.Items[0].NetPayable);
            Assert.Equal(3, report.Items[0].DaysWaiting);
            Assert.Equal(2, report.Count);
            Assert.Equal(10000m, report.TotalNetPayable);
            Assert.Equal(3000m, report.ReadyToPayNetPayable);
        }
    }
}
