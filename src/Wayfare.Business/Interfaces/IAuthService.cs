using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;

namespace Wayfare.Business.Interfaces
{
    public interface IAuthService
    {
        // Both return null when credentials/9token are invalid ( the controller turn that into 401)
        Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default);
        Task<AuthResponse?> RefreshAsync(RefreshRequest request, CancellationToken ct = default);

        // Throws BusinessRuleException when the current password is wrong or the new one is too weak.
        Task ChangePasswordAsync(string identityUserId, ChangePasswordRequest request, CancellationToken ct = default);

        // Revokes the given refresh token. Always succeeds, even for an unknown or expired token.
        Task LogoutAsync(RefreshRequest request, CancellationToken ct = default);
    }
}