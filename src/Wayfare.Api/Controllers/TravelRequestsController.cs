using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Api.Extensions;
using Wayfare.Business.Dtos;
using Wayfare.Business.Interfaces;

namespace Wayfare.Api.Controllers;

[ApiController]
[Route("api/travel-requests")]
[Authorize]
public class TravelRequestsController(ITravelRequestService service, IApprovalService approvals) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<TravelRequestDto>> Create(TravelRequestSaveDto dto, CancellationToken ct)
    {
        var created = await service.CreateAsync(User.GetEmployeeId(), dto, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet("mine")]
    public async Task<ActionResult<PagedResult<TravelRequestDto>>> Mine([FromQuery] TravelRequestQuery query, CancellationToken ct) =>
        Ok(await service.GetMineAsync(User.GetEmployeeId(), query, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TravelRequestDto>> Get(int id, CancellationToken ct) =>
        Ok(await service.GetAsync(User.GetEmployeeId(), id, ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TravelRequestDto>> Update(int id, TravelRequestUpdateDto dto, CancellationToken ct) =>
        Ok(await service.UpdateAsync(User.GetEmployeeId(), id, dto, ct));

    [HttpPost("{id:int}/segments")]
    public async Task<ActionResult<TravelRequestDto>> AddSegment(int id, ItinerarySegmentSaveDto dto, CancellationToken ct) =>
        Ok(await service.AddSegmentAsync(User.GetEmployeeId(), id, dto, ct));

    [HttpDelete("{id:int}/segments/{segmentId:int}")]
    public async Task<ActionResult<TravelRequestDto>> RemoveSegment(int id, int segmentId, CancellationToken ct) =>
        Ok(await service.RemoveSegmentAsync(User.GetEmployeeId(), id, segmentId, ct));

    [HttpPost("{id:int}/submit")]
    public async Task<ActionResult<TravelRequestDto>> Submit(int id, CancellationToken ct) =>
        Ok(await approvals.SubmitAsync(User.GetEmployeeId(), id, ct));

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<TravelRequestDto>> Cancel(int id, CancellationToken ct) =>
        Ok(await approvals.CancelAsync(User.GetEmployeeId(), id, ct));
}