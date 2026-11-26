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
    }
}
