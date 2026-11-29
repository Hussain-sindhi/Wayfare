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

        public Task<List<Employee>> GetActiveInRoleAsync(string roleName, CancellationToken ct = default) =>
        (from e in db.Employees.AsNoTracking()
        join ur in db.UserRoles on e.IdentityUserId equals ur.UserId
        join r in db.Roles on ur.RoleId equals r.Id
        where r.Name == roleName && e.IsActive
        orderby e.FullName
        select e).ToListAsync(ct);

        public Task<int?> GetDepartmentIdHeadedByAsync(int employeeId, CancellationToken ct = default) =>
            db.Departments.AsNoTracking()
                .Where(d => d.HeadEmployeeId == employeeId)
                .OrderBy(d => d.Id)
                .Select(d => (int?)d.Id)
                .FirstOrDefaultAsync(ct);
    }
}
