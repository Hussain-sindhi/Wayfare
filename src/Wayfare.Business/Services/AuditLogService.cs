using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class AuditLogService(IAuditLogRepository logs) : IAuditLogService
    {
        public async Task<PagedResult<AuditLogDto>> GetPageAsync(AuditLogQuery query, CancellationToken ct = default)
        {
            var fromDate = query.From?.Date;
            var toDate = query.To?.Date;
            if (fromDate > toDate)
                throw new BusinessRuleException("The 'from' date cannot be after the 'to' date.");

            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, Limits.MaxAuditPageSize);

            var (rows, total) = await logs.GetPageAsync(
                Clean(query.EntityName), query.EntityId, Clean(query.Action), Clean(query.UserId),
                fromDate, toDate?.AddDays(1), page, pageSize, ct);

            return new PagedResult<AuditLogDto>
            {
                Items = rows.Select(r => new AuditLogDto
                {
                    Id = r.Id,
                    EntityName = r.EntityName,
                    EntityId = r.EntityId,
                    Action = r.Action,
                    OldValues = r.OldValues,
                    NewValues = r.NewValues,
                    UserId = r.UserId,
                    UserLabel = r.UserEmail ?? r.UserId,
                    Timestamp = r.Timestamp
                }).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
