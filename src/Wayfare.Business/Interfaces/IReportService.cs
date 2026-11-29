using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;

namespace Wayfare.Business.Interfaces
{
    public interface IReportService
    {
        Task<SpendByDepartmentReportDto> GetSpendByDepartmentAsync(int employeeId, bool canViewAll, ReportQuery query, CancellationToken ct = default);
        Task<PolicyViolationsReportDto> GetPolicyViolationsAsync(int employeeId, bool canViewAll, ReportQuery query, CancellationToken ct = default);
        Task<PendingReimbursementsReportDto> GetPendingReimbursementsAsync(CancellationToken ct = default);
    }
}
