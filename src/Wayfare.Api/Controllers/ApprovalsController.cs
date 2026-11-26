using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Api.Extensions;
using Wayfare.Business.Dtos;
using Wayfare.Business.Interfaces;

namespace Wayfare.Api.Controllers
{
        [ApiController]
        [Route("api/approvals")]
        [Authorize]   // authority comes from being the assigned approver or delegate; the service enforces it
        public class ApprovalsController(IApprovalService service) : ControllerBase
        {
            // Only the steps this person can act on right now (earlier tiers already approved).
            [HttpGet("~/api/pending-approvals")]
            public async Task<ActionResult<List<PendingApprovalDto>>> Pending(CancellationToken ct) =>
                Ok(await service.GetPendingAsync(User.GetEmployeeId(), ct));

            [HttpPost("{stepId:int}/decide")]
            public async Task<ActionResult<ApprovalDecisionResultDto>> Decide(int stepId, ApprovalDecideDto dto, CancellationToken ct) =>
                Ok(await service.DecideAsync(User.GetEmployeeId(), stepId, dto, ct));
        }
}
