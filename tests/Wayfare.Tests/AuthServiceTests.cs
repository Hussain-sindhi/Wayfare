using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Moq;
using Wayfare.Business.Dtos;
using Wayfare.Business.Interfaces;
using Wayfare.Business.Services;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class AuthServiceTests
    {
        private readonly Mock<IRefreshTokenRepository> _tokens = new();
        private readonly Mock<IJwtTokenService> _jwt = new();
        private readonly AuthService _sut;

        public AuthServiceTests()
        {
            // UserManager has a big constructor; none of it is used by logout, so nulls are fine.
            var userManager = new Mock<UserManager<IdentityUser>>(
                Mock.Of<IUserStore<IdentityUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);

            _jwt.Setup(j => j.HashToken("raw-token")).Returns("hashed");

            _sut = new AuthService(
                userManager.Object, new Mock<IEmployeeRepository>().Object, _tokens.Object, _jwt.Object,
                Options.Create(new JwtSettings()));
        }

        [Fact]
        public async Task Logout_RevokesTheActiveToken()
        {
            var stored = new RefreshToken { TokenHash = "hashed", ExpiresAt = DateTime.UtcNow.AddDays(1) };
            _tokens.Setup(t => t.GetByHashAsync("hashed", It.IsAny<CancellationToken>())).ReturnsAsync(stored);

            await _sut.LogoutAsync(new RefreshRequest { RefreshToken = "raw-token" }, default);

            Assert.NotNull(stored.RevokedAt);
            _tokens.Verify(t => t.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Logout_UnknownToken_DoesNothingAndDoesNotFail()
        {
            await _sut.LogoutAsync(new RefreshRequest { RefreshToken = "raw-token" }, default);

            _tokens.Verify(t => t.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Logout_AlreadyRevokedToken_IsLeftAlone()
        {
            var revokedAt = DateTime.UtcNow.AddHours(-1);
            var stored = new RefreshToken { TokenHash = "hashed", ExpiresAt = DateTime.UtcNow.AddDays(1), RevokedAt = revokedAt };
            _tokens.Setup(t => t.GetByHashAsync("hashed", It.IsAny<CancellationToken>())).ReturnsAsync(stored);

            await _sut.LogoutAsync(new RefreshRequest { RefreshToken = "raw-token" }, default);

            Assert.Equal(revokedAt, stored.RevokedAt);
            _tokens.Verify(t => t.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
