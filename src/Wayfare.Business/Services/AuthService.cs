using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class AuthService(
            UserManager<IdentityUser> userManager,
            IEmployeeRepository employees,
            IRefreshTokenRepository refreshTokens,
            IJwtTokenService jwt,
            IOptions<JwtSettings> options) : IAuthService
    {
        public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default)
        {
            var user = await userManager.FindByEmailAsync(request.Email);
            if (user is null) return null;
            if (await userManager.IsLockedOutAsync(user)) return null;

            if (!await userManager.CheckPasswordAsync(user, request.Password))
            {
                await userManager.AccessFailedAsync(user);   // counts toward lockout
                return null;
            }

            await userManager.ResetAccessFailedCountAsync(user);
            return await IssueAsync(user, ct);
        }

        public async Task<AuthResponse?> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
        {
            var stored = await refreshTokens.GetByHashAsync(jwt.HashToken(request.RefreshToken), ct);
            if (stored is null || !stored.IsActive) return null;

            var user = await userManager.FindByIdAsync(stored.IdentityUserId);
            if (user is null || await userManager.IsLockedOutAsync(user)) return null;

            // Rotation: the old token dies, a new pair is issued (saved together in IssueAsync).
            stored.RevokedAt = DateTime.UtcNow;
            return await IssueAsync(user, ct);
        }

        public async Task LogoutAsync(RefreshRequest request, CancellationToken ct = default)
        {
            var stored = await refreshTokens.GetByHashAsync(jwt.HashToken(request.RefreshToken), ct);
            if (stored is null || !stored.IsActive) return;   // nothing to revoke; logout never reveals anything

            stored.RevokedAt = DateTime.UtcNow;
            await refreshTokens.SaveChangesAsync(ct);
        }

        public async Task ChangePasswordAsync(string identityUserId, ChangePasswordRequest request, CancellationToken ct = default)
        {
            var user = await userManager.FindByIdAsync(identityUserId)
                ?? throw new NotFoundException("User not found.");

            var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (!result.Succeeded)
                throw new BusinessRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));

            // Other devices must log in again with the new password.
            await refreshTokens.RevokeAllForUserAsync(user.Id, DateTime.UtcNow, ct);
        }

        private async Task<AuthResponse?> IssueAsync(IdentityUser user, CancellationToken ct)
        {
            var employee = await employees.GetByIdentityUserIdAsync(user.Id, ct);
            if (employee is null || !employee.IsActive) return null;

            var roles = (await userManager.GetRolesAsync(user)).ToArray();
            var (accessToken, expiresAt) = jwt.CreateAccessToken(user.Id, employee.Email, employee.Id, roles);

            var refreshToken = jwt.GenerateRefreshToken();
            await refreshTokens.AddAsync(new RefreshToken
            {
                IdentityUserId = user.Id,
                TokenHash = jwt.HashToken(refreshToken),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(options.Value.RefreshTokenDays)
            }, ct);
            await refreshTokens.SaveChangesAsync(ct);

            return new AuthResponse
            {
                AccessToken = accessToken,
                AccessTokenExpiresAt = expiresAt,
                RefreshToken = refreshToken,
                EmployeeId = employee.Id,
                FullName = employee.FullName,
                Email = employee.Email,
                Roles = roles
            };
        }
    }
}
