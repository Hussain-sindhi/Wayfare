using System;
using System.Collections.Generic;
using System.Text;
using Moq;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Services;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class AuditLogServiceTests
    {
        private readonly Mock<IAuditLogRepository> _logs = new();
        private readonly AuditLogService _sut;

        public AuditLogServiceTests()
        {
            _sut = new AuditLogService(_logs.Object);
            _logs.Setup(l => l.GetPageAsync(
                    It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<string?>(), It.IsAny<string?>(),
                    It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync((new List<AuditLogRow>(), 0));
        }

        [Fact]
        public async Task PageSizeAndPage_AreClamped()
        {
            await _sut.GetPageAsync(new AuditLogQuery { Page = -4, PageSize = 1000 }, default);

            _logs.Verify(l => l.GetPageAsync(
                null, null, null, null, null, null, 1, Limits.MaxAuditPageSize, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task FromAfterTo_IsRejected()
        {
            var query = new AuditLogQuery { From = new DateTime(2026, 12, 1), To = new DateTime(2026, 11, 1) };

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.GetPageAsync(query, default));
        }
    }
}
