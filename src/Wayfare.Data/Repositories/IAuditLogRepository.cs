using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Data.Repositories
{
    public interface IAuditLogRepository
    {
        // toExclusiveUtc is the first moment NOT included.
        Task<(List<AuditLogRow> Items, int TotalCount)> GetPageAsync(
            string? entityName, int? entityId, string? action, string? userId,
            DateTime? fromUtc, DateTime? toExclusiveUtc, int page, int pageSize, CancellationToken ct = default);
    }
}
