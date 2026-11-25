using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public interface ITravelRequestRepository
    {
        Task<long> NextRequestSequenceAsync(CancellationToken ct = default);
        Task AddAsync(TravelRequest request, CancellationToken ct = default);

        // Tracked, with Segments loaded. Used by every write operation.
        Task<TravelRequest?> GetByIdAsync(int id, CancellationToken ct = default);


        // Read-only, newest first.
        Task<(List<TravelRequest> Items, int TotalCount)> GetMineAsync(
            int employeeId, RequestStatus? status, int page, int pageSize, CancellationToken ct = default);


        // Makes EF compare against the RowVersion the client saw (optimistic concurrency).
        void SetOriginalRowVersion(TravelRequest request, byte[] rowVersion);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
