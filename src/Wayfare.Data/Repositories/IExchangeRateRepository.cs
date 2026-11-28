using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public interface IExchangeRateRepository
    {
        Task<ExchangeRate?> GetAsync(string currency, CancellationToken ct = default);   // tracked
        Task<List<ExchangeRate>> GetAllAsync(CancellationToken ct = default);           // read-only
        Task AddAsync(ExchangeRate rate, CancellationToken ct = default);
        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
