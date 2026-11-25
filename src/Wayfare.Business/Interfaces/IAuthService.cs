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
    }
}