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
    }
}
