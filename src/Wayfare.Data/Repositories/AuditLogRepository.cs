using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Data.Repositories
{
    public class AuditLogRepository(AppDbContext db) : IAuditLogRepository
    {
        public async Task<(List<AuditLogRow> Items, int TotalCount)> GetPageAsync(
            string? entityName, int? entityId, string? action, string? userId,
            DateTime? fromUtc, DateTime? toExclusiveUtc, int page, int pageSize, CancellationToken ct = default)
        {
            // Left join to Identity users so the viewer can show an email instead of a GUID.
            var query =
                from a in db.AuditLogs.AsNoTracking()
                join u in db.Users on a.UserId equals u.Id into users
                from u in users.DefaultIfEmpty()
                select new { Log = a, Email = u != null ? u.Email : null };

            if (!string.IsNullOrEmpty(entityName)) query = query.Where(x => x.Log.EntityName == entityName);
            if (entityId.HasValue) query = query.Where(x => x.Log.EntityId == entityId.Value);
            if (!string.IsNullOrEmpty(action)) query = query.Where(x => x.Log.Action == action);
            if (!string.IsNullOrEmpty(userId)) query = query.Where(x => x.Log.UserId == userId);
            if (fromUtc.HasValue) query = query.Where(x => x.Log.Timestamp >= fromUtc.Value);
            if (toExclusiveUtc.HasValue) query = query.Where(x => x.Log.Timestamp < toExclusiveUtc.Value);

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(x => x.Log.Timestamp).ThenByDescending(x => x.Log.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new AuditLogRow(
                    x.Log.Id, x.Log.EntityName, x.Log.EntityId, x.Log.Action,
                    x.Log.OldValues, x.Log.NewValues, x.Log.UserId, x.Email, x.Log.Timestamp))
                .ToListAsync(ct);

            return (items, total);
        }
    }
}
