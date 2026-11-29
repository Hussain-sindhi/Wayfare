using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Business.Interfaces
{
    // A thin wrapper over ASP.NET Identity so user rules can be tested without Identity.
    // Every method throws BusinessRuleException with Identity's own messages when Identity refuses.
    public interface IIdentityGateway
    {
        Task<string> CreateUserAsync(string email, string password, CancellationToken ct = default);   // returns the Identity user id
        Task DeleteUserAsync(string userId, CancellationToken ct = default);
        Task<IReadOnlyList<string>> GetRolesAsync(string userId, CancellationToken ct = default);
        Task SetRolesAsync(string userId, IReadOnlyCollection<string> roles, CancellationToken ct = default);   // replaces the set
        Task ResetPasswordAsync(string userId, string newPassword, CancellationToken ct = default);
    }
}
