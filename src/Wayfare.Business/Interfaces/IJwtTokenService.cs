using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Business.Interfaces
{
    public interface IJwtTokenService
    {
        (string Token, DateTime ExpiresAt) CreateAccessToken(
        string userId, string email, int employeeId, IEnumerable<string> roles);

        string GenerateRefreshToken();
        string HashToken(string token);
    }
}