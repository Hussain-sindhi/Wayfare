using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Interfaces;

namespace Wayfare.Api.Controllers
{
    [ApiController]
    [Route("api/travel-desk")]
    [Authorize(Roles = Roles.TravelDesk + "," + Roles.Admin)]
    public class TravelDeskController(ITravelDeskService service) : ControllerBase
    {
        [HttpGet("queue")]
        public async Task<ActionResult<PagedResult<TravelRequestDto>>> Queue([FromQuery] TravelRequestQuery query, CancellationToken ct) =>
            Ok(await service.GetQueueAsync(query, ct));

        [HttpPut("requests/{id:int}/segments/{segmentId:int}/booking")]
        public async Task<ActionResult<TravelRequestDto>> RecordBooking(int id, int segmentId, BookingRecordDto dto, CancellationToken ct) =>
            Ok(await service.RecordBookingAsync(id, segmentId, dto, ct));

        [HttpPost("requests/{id:int}/mark-recorded")]
        public async Task<ActionResult<TravelRequestDto>> MarkRecorded(int id, CancellationToken ct) =>
            Ok(await service.MarkItineraryRecordedAsync(id, ct));

        [HttpPost("requests/{id:int}/complete")]
        public async Task<ActionResult<TravelRequestDto>> Complete(int id, CancellationToken ct) =>
            Ok(await service.CompleteAsync(id, ct));
    }
}
