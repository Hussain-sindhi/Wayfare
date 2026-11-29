using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Api.Extensions;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Interfaces;

namespace Wayfare.Api.Controllers
{
    [ApiController]
    [Route("api/tickets")]
    [Authorize]
    public class TicketsController(ITicketService service) : ControllerBase
    {
        private const string StaffRoles = Roles.TravelDesk + "," + Roles.Admin;

        private bool IsStaff => User.IsInRole(Roles.TravelDesk) || User.IsInRole(Roles.Admin);

        [HttpPost]
        public async Task<ActionResult<TicketDto>> Create(TicketCreateDto dto, CancellationToken ct)
        {
            var created = await service.CreateAsync(User.GetEmployeeId(), dto, ct);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        [HttpGet("mine")]
        public async Task<ActionResult<PagedResult<TicketSummaryDto>>> Mine([FromQuery] TicketQuery query, CancellationToken ct) =>
            Ok(await service.GetMineAsync(User.GetEmployeeId(), query, ct));

        // The travel desk queue.
        [HttpGet]
        [Authorize(Roles = StaffRoles)]
        public async Task<ActionResult<PagedResult<TicketSummaryDto>>> Queue([FromQuery] TicketQuery query, CancellationToken ct) =>
            Ok(await service.GetQueueAsync(User.GetEmployeeId(), query, ct));

        [HttpGet("assignees")]
        [Authorize(Roles = StaffRoles)]
        public async Task<ActionResult<List<AssigneeDto>>> Assignees(CancellationToken ct) =>
            Ok(await service.GetAssigneesAsync(ct));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<TicketDto>> Get(int id, CancellationToken ct) =>
            Ok(await service.GetAsync(User.GetEmployeeId(), IsStaff, id, ct));

        [HttpPost("{id:int}/comments")]
        public async Task<ActionResult<TicketDto>> AddComment(int id, TicketCommentCreateDto dto, CancellationToken ct) =>
            Ok(await service.AddCommentAsync(User.GetEmployeeId(), IsStaff, id, dto, ct));

        [HttpPatch("{id:int}/assign")]
        [Authorize(Roles = StaffRoles)]
        public async Task<ActionResult<TicketDto>> Assign(int id, TicketAssignDto dto, CancellationToken ct) =>
            Ok(await service.AssignAsync(User.GetEmployeeId(), id, dto, ct));

        [HttpPatch("{id:int}/status")]
        public async Task<ActionResult<TicketDto>> ChangeStatus(int id, TicketStatusDto dto, CancellationToken ct) =>
            Ok(await service.ChangeStatusAsync(User.GetEmployeeId(), IsStaff, id, dto, ct));
    }
}
