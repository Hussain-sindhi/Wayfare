using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public interface IUserAdminRepository
    {
        Task<(List<UserRow> Items, int TotalCount)> GetPageAsync(
            string? search, int? departmentId, string? role, bool? isActive, int page, int pageSize, CancellationToken ct = default);

        Task<UserRow?> GetRowAsync(int employeeId, CancellationToken ct = default);   // read-only
        Task<Employee?> GetForUpdateAsync(int employeeId, CancellationToken ct = default);   // tracked

        Task<bool> EmailExistsAsync(string email, int? excludeEmployeeId, CancellationToken ct = default);
        Task<bool> CodeExistsAsync(string employeeCode, int? excludeEmployeeId, CancellationToken ct = default);

        // Active employees holding the role, optionally leaving one person out (used for "last admin" checks).
        Task<int> CountActiveInRoleAsync(string roleName, int? excludeEmployeeId, CancellationToken ct = default);
        Task<int> CountActiveDirectReportsAsync(int employeeId, CancellationToken ct = default);

        Task AddAsync(Employee employee, CancellationToken ct = default);
        void Detach(Employee employee);   // drops a failed pending insert so later saves don't retry it
        void SetOriginalRowVersion(Employee employee, byte[] rowVersion);
        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
