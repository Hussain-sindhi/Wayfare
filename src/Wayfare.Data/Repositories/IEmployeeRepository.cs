using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public interface IEmployeeRepository
    {
        Task<Employee?> GetByIdentityUserIdAsync(string IdentityUserId, CancellationToken ct = default);
    }
}
