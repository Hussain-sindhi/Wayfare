using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public class RefreshTokenRepository(AppDbContext db) : IRefreshTokenRepository
    {
        public async Task AddAsync(RefreshToken token, CancellationToken ct = default) =>
            await db.RefreshTokens.AddAsync(token, ct);

        public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default) =>
            db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

        public Task RevokeAllForUserAsync(string identityUserId, DateTime nowUtc, CancellationToken ct = default) =>
    db.RefreshTokens
        .Where(t => t.IdentityUserId == identityUserId && t.RevokedAt == null)
        .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)nowUtc), ct);
    }
}
