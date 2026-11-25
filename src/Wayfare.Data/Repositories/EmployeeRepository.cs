using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public class EmployeeRepository(AppDbContext db) : IEmployeeRepository
    {
        public Task<Employee?> GetByIdentityUserIdAsync(string UserIdentityId, CancellationToken ct = default) =>
            db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.IdentityUserId == UserIdentityId, ct);
    }
}
