using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public class DepartmentRepository(AppDbContext db) : IDepartmentRepository
    {
        public Task<List<Department>> GetAllAsync(CancellationToken ct = default) =>
            db.Departments.AsNoTracking().Include(d => d.HeadEmployee).OrderBy(d => d.Name).ToListAsync(ct);

        public Task<Department?> GetByIdAsync(int id, CancellationToken ct = default) =>
            db.Departments.Include(d => d.HeadEmployee).FirstOrDefaultAsync(d => d.Id == id, ct);

        public Task<bool> ExistsAsync(int id, CancellationToken ct = default) =>
            db.Departments.AnyAsync(d => d.Id == id, ct);

        public Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken ct = default) =>
            db.Departments.AnyAsync(d => d.Name == name && (excludeId == null || d.Id != excludeId), ct);

        public Task<bool> CostCenterExistsAsync(string costCenter, int? excludeId, CancellationToken ct = default) =>
            db.Departments.AnyAsync(d => d.CostCenter == costCenter && (excludeId == null || d.Id != excludeId), ct);

        public async Task AddAsync(Department department, CancellationToken ct = default) =>
            await db.Departments.AddAsync(department, ct);

        public void SetOriginalRowVersion(Department department, byte[] rowVersion) =>
            db.Entry(department).Property(d => d.RowVersion).OriginalValue = rowVersion;

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    }
}
