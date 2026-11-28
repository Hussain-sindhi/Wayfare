using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public class ExchangeRateRepository(AppDbContext db) : IExchangeRateRepository
    {
        public Task<ExchangeRate?> GetAsync(string currency, CancellationToken ct = default) =>
       db.ExchangeRates.FirstOrDefaultAsync(r => r.Currency == currency, ct);

        public Task<List<ExchangeRate>> GetAllAsync(CancellationToken ct = default) =>
            db.ExchangeRates.AsNoTracking().OrderBy(r => r.Currency).ToListAsync(ct);

        public async Task AddAsync(ExchangeRate rate, CancellationToken ct = default) =>
            await db.ExchangeRates.AddAsync(rate, ct);

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    }
}
