using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Interfaces;

namespace Wayfare.Api.Controllers
{
    [ApiController]
    [Route("api/admin/audit-logs")]
    [Authorize(Roles = Roles.Admin)]
    public class AdminAuditLogsController(IAuditLogService service) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<PagedResult<AuditLogDto>>> Get([FromQuery] AuditLogQuery query, CancellationToken ct) =>
            Ok(await service.GetPageAsync(query, ct));
    }
}
