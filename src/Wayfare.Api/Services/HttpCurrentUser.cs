using System.Security.Claims;
using Wayfare.Data;

namespace Wayfare.Api.Services
{
    public class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser        
    {
        public string? UserId => accessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
