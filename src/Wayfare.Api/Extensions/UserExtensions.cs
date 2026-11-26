using System.Security.Claims;
using Wayfare.Business.Constants;
using Wayfare.Business.Exceptions;

namespace Wayfare.Api.Extensions
{
    public static class UserExtensions
    {
        public static int GetEmployeeId(this ClaimsPrincipal user)
        {
            var value = user.FindFirstValue(ClaimNames.EmployeeId);
            return int.TryParse(value, out var id)
                ? id
                : throw new ForbiddenException("Your token does not contain an employee id.");
        }
    }
}
