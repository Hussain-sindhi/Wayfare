using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public class TicketRepository(AppDbContext db) : ITicketRepository
    {
        public async Task<long> NextTicketSequenceAsync(CancellationToken ct = default)
        {
            var connection = db.Database.GetDbConnection();
            await db.Database.OpenConnectionAsync(ct);
            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = $"SELECT NEXT VALUE FOR {AppDbContext.TicketSequence}";
                return Convert.ToInt64(await command.ExecuteScalarAsync(ct));
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }

        public async Task AddAsync(SupportTicket ticket, CancellationToken ct = default) =>
            await db.SupportTickets.AddAsync(ticket, ct);

        public Task<SupportTicket?> GetByIdAsync(int id, CancellationToken ct = default) =>
            db.SupportTickets
                .Include(t => t.Comments).ThenInclude(c => c.Author)
                .Include(t => t.RaisedBy)
                .Include(t => t.AssignedTo)
                .Include(t => t.TravelRequest)
                .AsSplitQuery()
                .FirstOrDefaultAsync(t => t.Id == id, ct);

        public async Task<(List<SupportTicket> Items, int TotalCount)> GetMineAsync(
            int employeeId, TicketStatus? status, int page, int pageSize, CancellationToken ct = default)
        {
            var query = db.SupportTickets.AsNoTracking().Where(t => t.RaisedById == employeeId);
            if (status.HasValue) query = query.Where(t => t.Status == status.Value);

            var total = await query.CountAsync(ct);
            var items = await query
                .Include(t => t.RaisedBy).Include(t => t.AssignedTo)
                .OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync(ct);

            return (items, total);
        }

        public async Task<(List<SupportTicket> Items, int TotalCount)> GetQueueAsync(
            TicketStatus? status, bool unassignedOnly, int? assignedToId, int page, int pageSize, CancellationToken ct = default)
        {
            var query = db.SupportTickets.AsNoTracking().AsQueryable();
            if (status.HasValue) query = query.Where(t => t.Status == status.Value);
            if (unassignedOnly) query = query.Where(t => t.AssignedToId == null);
            if (assignedToId.HasValue) query = query.Where(t => t.AssignedToId == assignedToId.Value);

            var total = await query.CountAsync(ct);
            var items = await query
                .Include(t => t.RaisedBy).Include(t => t.AssignedTo)
                .OrderBy(t => t.CreatedAt).ThenBy(t => t.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync(ct);

            return (items, total);
        }

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    }
}
