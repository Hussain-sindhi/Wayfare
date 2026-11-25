using System;
using System.Collections.Generic;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Wayfare.Business.Constants;
using Wayfare.Business.Interfaces;

namespace Wayfare.Business.Services
{
    public class JwtTokenService(IOptions<JwtSettings> options) : IJwtTokenService
    {
        private readonly JwtSettings _settings = options.Value;
        public (string Token, DateTime ExpiresAt) CreateAccessToken(
           string userId, string email, int employeeId, IEnumerable<string> roles)
        {
            var claims = new List<Claim>
            {
                new (ClaimNames.UserId, userId),
                new (ClaimNames.Email, email),
                new (ClaimNames.EmployeeId, employeeId.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };
            claims.AddRange(roles.Select(r => new Claim(ClaimNames.Role, r)));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var now = DateTime.UtcNow;
            var expires = now.AddMinutes(_settings.AccessTokenMinutes);

            var token = new JwtSecurityToken(
                issuer: _settings.Issuer,
                audience: _settings.Audience,
                claims: claims,
                notBefore: now,
                expires: expires,
                signingCredentials: credentials);

            return (new JwtSecurityTokenHandler().WriteToken(token), expires);
        }

        public string GenerateRefreshToken() =>
            Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        public string HashToken(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
