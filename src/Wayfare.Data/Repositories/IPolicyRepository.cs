using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Repositories
{
    public interface IPolicyRepository
    {
        // Returns the department-specific AND company-wide policy rows for a grade (0 to 2 rows).
        // Choosing between them is a business rule, so it lives in PolicyService.
        Task<List<TravelPolicy>> GetCandidatesAsync(int departmentId, string grade, CancellationToken ct = default);


        // ---- admin ----
        Task<List<TravelPolicy>> GetAllAsync(int? departmentId, bool companyWideOnly, CancellationToken ct = default);
        Task<TravelPolicy?> GetByIdAsync(int id, CancellationToken ct = default);   // tracked
        Task<bool> ExistsAsync(int? departmentId, string grade, int? excludeId, CancellationToken ct = default);

        // Active employees of this grade whose department has no policy of its own for the grade.
        Task<int> CountEmployeesRelyingOnCompanyPolicyAsync(string grade, CancellationToken ct = default);

        Task AddAsync(TravelPolicy policy, CancellationToken ct = default);
        void Remove(TravelPolicy policy);
        void SetOriginalRowVersion(TravelPolicy policy, byte[] rowVersion);
        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
