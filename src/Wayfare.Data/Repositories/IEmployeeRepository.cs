using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public interface IEmployeeRepository
    {
        Task<Employee?> GetByIdentityUserIdAsync(string identityUserId, CancellationToken ct = default);
        Task<Employee?> GetWithDepartmentAsync(int id, CancellationToken ct = default);


        // Used to resolve the Tier 3 executive. Takes a role name string because Data cannot see Business constants.
        Task<Employee?> GetFirstActiveInRoleAsync(string roleName, CancellationToken ct = default);


        // Read-only lookup used for notifications and escalation.
        Task<Employee?> GetByIdAsync(int id, CancellationToken ct = default);


        Task<List<Employee>> GetActiveInRoleAsync(string roleName, CancellationToken ct = default);

        // The department this person is head of, or null if they head none.
        Task<int?> GetDepartmentIdHeadedByAsync(int employeeId, CancellationToken ct = default);
    }
}
