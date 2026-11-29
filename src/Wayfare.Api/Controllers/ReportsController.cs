using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Api.Extensions;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Interfaces;

namespace Wayfare.Api.Controllers
{
    [ApiController]
    [Route("api/reports")]
    [Authorize]
    public class ReportsController(IReportService service) : ControllerBase
    {
        private const string ReportRoles = Roles.Finance + "," + Roles.Admin + "," + Roles.DepartmentHead;
        private const string FinanceRoles = Roles.Finance + "," + Roles.Admin;

        // Finance and Admin see every department; a department head is limited to their own (enforced in the service).
        private bool CanViewAll => User.IsInRole(Roles.Finance) || User.IsInRole(Roles.Admin);

        [HttpGet("spend-by-department")]
        [Authorize(Roles = ReportRoles)]
        public async Task<ActionResult<SpendByDepartmentReportDto>> SpendByDepartment([FromQuery] ReportQuery query, CancellationToken ct) =>
            Ok(await service.GetSpendByDepartmentAsync(User.GetEmployeeId(), CanViewAll, query, ct));

        [HttpGet("policy-violations")]
        [Authorize(Roles = ReportRoles)]
        public async Task<ActionResult<PolicyViolationsReportDto>> PolicyViolations([FromQuery] ReportQuery query, CancellationToken ct) =>
            Ok(await service.GetPolicyViolationsAsync(User.GetEmployeeId(), CanViewAll, query, ct));

        [HttpGet("pending-reimbursements")]
        [Authorize(Roles = FinanceRoles)]
        public async Task<ActionResult<PendingReimbursementsReportDto>> PendingReimbursements(CancellationToken ct) =>
            Ok(await service.GetPendingReimbursementsAsync(ct));
    }
}
