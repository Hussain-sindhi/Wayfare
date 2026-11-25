using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public class TravelRequestRepository(AppDbContext db) : ITravelRequestRepository
    {
        public async Task<long> NextRequestSequenceAsync(CancellationToken ct = default)
        {
            // Plain ADO.NET on purpose: SQL Server rejects NEXT VALUE FOR inside the derived table that EF's SqlQuery would wrap around it.
            var connection = db.Database.GetDbConnection();
            await db.Database.OpenConnectionAsync(ct);
            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = $"SELECT NEXT VALUE FOR {AppDbContext.TravelRequestSequence}";
                var result = await command.ExecuteScalarAsync(ct);
                return Convert.ToInt64(result);
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }

        public async Task AddAsync(TravelRequest request, CancellationToken ct = default) =>
        await db.TravelRequests.AddAsync(request, ct);

        public Task<TravelRequest?> GetByIdAsync(int id, CancellationToken ct = default) =>
            db.TravelRequests.Include(r => r.Segments).FirstOrDefaultAsync(r => r.Id == id, ct);

        public async Task<(List<TravelRequest> Items, int TotalCount)> GetMineAsync(
            int employeeId, RequestStatus? status, int page, int pageSize, CancellationToken ct = default)
        {
            var query = db.TravelRequests.AsNoTracking().Where(r => r.EmployeeId == employeeId);
            if (status.HasValue)
                query = query.Where(r => r.Status == status.Value);

            var total = await query.CountAsync(ct);
            var items = await query
                .Include(r => r.Segments)
                .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .ToListAsync(ct);

            return (items, total);
        }

        public void SetOriginalRowVersion(TravelRequest request, byte[] rowVersion) =>
            db.Entry(request).Property(r => r.RowVersion).OriginalValue = rowVersion;

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    }
}
