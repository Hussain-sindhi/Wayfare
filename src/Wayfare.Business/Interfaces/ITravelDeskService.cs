using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;

namespace Wayfare.Business.Interfaces
{

    public interface ITravelDeskService
    {
        // Defaults to Approved. Also allows ItineraryRecorded and Completed.
        Task<PagedResult<TravelRequestDto>> GetQueueAsync(TravelRequestQuery query, CancellationToken ct = default);

        Task<TravelRequestDto> RecordBookingAsync(int requestId, int segmentId, BookingRecordDto dto, CancellationToken ct = default);

        // Approved -> ItineraryRecorded. Every segment must have a booking reference.
        Task<TravelRequestDto> MarkItineraryRecordedAsync(int requestId, CancellationToken ct = default);

        // ItineraryRecorded -> Completed, once the trip has ended.
        Task<TravelRequestDto> CompleteAsync(int requestId, CancellationToken ct = default);
    }
}
