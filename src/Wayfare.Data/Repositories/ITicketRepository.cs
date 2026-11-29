using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public interface ITicketRepository
    {
        Task<long> NextTicketSequenceAsync(CancellationToken ct = default);
        Task AddAsync(SupportTicket ticket, CancellationToken ct = default);

        // Tracked, with comments (+author), raiser, assignee and linked request loaded.
        Task<SupportTicket?> GetByIdAsync(int id, CancellationToken ct = default);

        Task<(List<SupportTicket> Items, int TotalCount)> GetMineAsync(
            int employeeId, TicketStatus? status, int page, int pageSize, CancellationToken ct = default);

        // Oldest first, for the travel desk queue.
        Task<(List<SupportTicket> Items, int TotalCount)> GetQueueAsync(
            TicketStatus? status, bool unassignedOnly, int? assignedToId, int page, int pageSize, CancellationToken ct = default);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
