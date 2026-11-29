using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public interface IRefreshTokenRepository
    {
        Task AddAsync(RefreshToken token, CancellationToken ct = default);
        Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);
        Task SaveChangesAsync(CancellationToken ct = default);
        Task RevokeAllForUserAsync(string identityUserId, DateTime nowUtc, CancellationToken ct = default);
    }
}
