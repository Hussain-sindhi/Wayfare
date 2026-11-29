using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;

namespace Wayfare.Business.Services
{
    public class IdentityGateway(UserManager<IdentityUser> users) : IIdentityGateway
    {
        public async Task<string> CreateUserAsync(string email, string password, CancellationToken ct = default)
        {
            var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            Check(await users.CreateAsync(user, password));
            return user.Id;
        }

        public async Task DeleteUserAsync(string userId, CancellationToken ct = default)
        {
            var user = await users.FindByIdAsync(userId);
            if (user is not null) await users.DeleteAsync(user);
        }

        public async Task<IReadOnlyList<string>> GetRolesAsync(string userId, CancellationToken ct = default) =>
            (await users.GetRolesAsync(await FindAsync(userId))).ToList();

        public async Task SetRolesAsync(string userId, IReadOnlyCollection<string> roles, CancellationToken ct = default)
        {
            var user = await FindAsync(userId);
            var current = await users.GetRolesAsync(user);

            var toRemove = current.Except(roles).ToList();
            var toAdd = roles.Except(current).ToList();

            if (toRemove.Count > 0) Check(await users.RemoveFromRolesAsync(user, toRemove));
            if (toAdd.Count > 0) Check(await users.AddToRolesAsync(user, toAdd));
        }

        public async Task ResetPasswordAsync(string userId, string newPassword, CancellationToken ct = default)
        {
            var user = await FindAsync(userId);

            // Validate first, so a weak password never leaves the account without a working one.
            foreach (var validator in users.PasswordValidators)
                Check(await validator.ValidateAsync(users, user, newPassword));

            user.PasswordHash = users.PasswordHasher.HashPassword(user, newPassword);
            Check(await users.UpdateAsync(user));

            await users.SetLockoutEndDateAsync(user, null);
            await users.ResetAccessFailedCountAsync(user);
        }

        private async Task<IdentityUser> FindAsync(string userId) =>
            await users.FindByIdAsync(userId) ?? throw new NotFoundException("The login account was not found.");

        private static void Check(IdentityResult result)
        {
            if (!result.Succeeded)
                throw new BusinessRuleException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
