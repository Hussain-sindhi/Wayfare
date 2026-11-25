using System.Security.Claims;
using Wayfare.Business.Constants;
using Wayfare.Data;

namespace Wayfare.Api.Services;

public class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string? UserId => accessor.HttpContext?.User.FindFirstValue(ClaimNames.UserId);
}