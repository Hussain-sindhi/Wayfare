using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Wayfare.Data.Repositories
{
    public class PolicyRepository(AppDbContext db) : IPolicyRepository
    {
       public Task<List<TravelPolicy>> GetCandidatesAsync(int departmentId, string grade, CancellationToken ct = default) =>
            db.TravelPolicies.AsNoTracking()
            .Where(p => p.Grade == grade && (p.DepartmentId == departmentId || p.DepartmentId == null))
            .ToListAsync(ct);

        public Task<List<TravelPolicy>> GetAllAsync(int? departmentId, bool companyWideOnly, CancellationToken ct = default)
        {
            IQueryable<TravelPolicy> query = db.TravelPolicies.AsNoTracking().Include(p => p.Department);

            if (companyWideOnly) query = query.Where(p => p.DepartmentId == null);
            else if (departmentId.HasValue) query = query.Where(p => p.DepartmentId == departmentId.Value);

            return query.OrderBy(p => p.DepartmentId).ThenBy(p => p.Grade).ToListAsync(ct);
        }

        public Task<TravelPolicy?> GetByIdAsync(int id, CancellationToken ct = default) =>
            db.TravelPolicies.Include(p => p.Department).FirstOrDefaultAsync(p => p.Id == id, ct);

        public Task<bool> ExistsAsync(int? departmentId, string grade, int? excludeId, CancellationToken ct = default) =>
            db.TravelPolicies.AnyAsync(p => p.DepartmentId == departmentId && p.Grade == grade
                                            && (excludeId == null || p.Id != excludeId), ct);

        public Task<int> CountEmployeesRelyingOnCompanyPolicyAsync(string grade, CancellationToken ct = default) =>
            db.Employees.CountAsync(e => e.IsActive && e.Grade == grade
                                         && !db.TravelPolicies.Any(p => p.Grade == grade && p.DepartmentId == e.DepartmentId), ct);

        public async Task AddAsync(TravelPolicy policy, CancellationToken ct = default) =>
            await db.TravelPolicies.AddAsync(policy, ct);

        public void Remove(TravelPolicy policy) => db.TravelPolicies.Remove(policy);

        public void SetOriginalRowVersion(TravelPolicy policy, byte[] rowVersion) =>
            db.Entry(policy).Property(p => p.RowVersion).OriginalValue = rowVersion;

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    }
}
