using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public class EmployeeRepository(AppDbContext db) : IEmployeeRepository
    {
       public Task<Employee?> GetByIdentityUserIdAsync(string identityUserId, CancellationToken ct = default) =>
       db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.IdentityUserId == identityUserId, ct);

        public Task<Employee?> GetWithDepartmentAsync(int id, CancellationToken ct = default) =>
            db.Employees.AsNoTracking().Include(e => e.Department).FirstOrDefaultAsync(e => e.Id == id, ct);

        public Task<Employee?> GetByIdAsync(int id, CancellationToken ct = default) =>
    db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);

        public Task<Employee?> GetFirstActiveInRoleAsync(string roleName, CancellationToken ct = default) =>
            (from e in db.Employees.AsNoTracking()
             join ur in db.UserRoles on e.IdentityUserId equals ur.UserId
             join r in db.Roles on ur.RoleId equals r.Id
             where r.Name == roleName && e.IsActive
             orderby e.Id
             select e).FirstOrDefaultAsync(ct);
    }
}
