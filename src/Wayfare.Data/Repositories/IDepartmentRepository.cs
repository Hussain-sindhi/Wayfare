using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{

    public interface IDepartmentRepository
    {
        Task<List<Department>> GetAllAsync(CancellationToken ct = default);          // read-only, with head
        Task<Department?> GetByIdAsync(int id, CancellationToken ct = default);      // tracked, with head
        Task<bool> ExistsAsync(int id, CancellationToken ct = default);
        Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken ct = default);
        Task<bool> CostCenterExistsAsync(string costCenter, int? excludeId, CancellationToken ct = default);
        Task AddAsync(Department department, CancellationToken ct = default);
        void SetOriginalRowVersion(Department department, byte[] rowVersion);
        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
