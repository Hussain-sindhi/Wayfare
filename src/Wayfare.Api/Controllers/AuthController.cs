using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;

namespace Wayfare.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController(IAuthService auth) : ControllerBase
    {
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<AuthResponse>> Login(LoginRequest request
            , CancellationToken ct)
        {
            var result = await auth.LoginAsync(request, ct);
            return result is null ? Unauthorized(
                new ProblemDetails { Title = "Invalid Email or Password.", Status = 401 }) : Ok(result);
        }

        [HttpPost("Refresh")]
        [AllowAnonymous]
        public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request, CancellationToken ct)
        {
            var result = await auth.RefreshAsync(request, ct);
            return result is null
                ? Unauthorized(new ProblemDetails { Title = "Invalid or expired refresh token.", Status = 401 })
                : Ok(result);
        }

        // Verification helper: shows what the server sees in your token. Safe to keep.
        [HttpGet("me")]
        [Authorize]
        public IActionResult Me() => Ok(new
        {
            userId = User.FindFirst(ClaimNames.UserId)?.Value,
            employeeId = User.FindFirst(ClaimNames.EmployeeId)?.Value,
            email = User.FindFirst(ClaimNames.Email)?.Value,
            roles = User.FindAll(ClaimNames.Role).Select(c => c.Value)
        });


        [HttpPost("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
        {
            var userId = User.FindFirst(ClaimNames.UserId)?.Value
                ?? throw new ForbiddenException("Your token does not contain a user id.");

            await auth.ChangePasswordAsync(userId, request, ct);
            return NoContent();
        }

        [HttpPost("logout")]
        [AllowAnonymous]   // the access token may already have expired; the refresh token is the credential
        public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken ct)
        {
            await auth.LogoutAsync(request, ct);
            return NoContent();
        }
    }
}
