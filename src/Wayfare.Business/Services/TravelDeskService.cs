using FluentValidation;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class TravelDeskService(
    ITravelRequestRepository requests,
    IEmployeeRepository employees,
    INotificationService notifications,
    IValidator<BookingRecordDto> bookingValidator,
    TimeProvider time) : ITravelDeskService
    {
        private static readonly RequestStatus[] QueueStatuses =
            { RequestStatus.Approved, RequestStatus.ItineraryRecorded, RequestStatus.Completed };

        public async Task<PagedResult<TravelRequestDto>> GetQueueAsync(TravelRequestQuery query, CancellationToken ct = default)
        {
            var status = query.Status ?? RequestStatus.Approved;
            if (!QueueStatuses.Contains(status))
                throw new BusinessRuleException("The travel desk queue only lists Approved, ItineraryRecorded and Completed requests.");

            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, Limits.MaxPageSize);

            var (items, total) = await requests.GetByStatusAsync(status, page, pageSize, ct);

            return new PagedResult<TravelRequestDto>
            {
                Items = items.Select(r => r.ToDto()).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        public async Task<TravelRequestDto> RecordBookingAsync(int requestId, int segmentId, BookingRecordDto dto, CancellationToken ct = default)
        {
            await bookingValidator.ValidateAndThrowAsync(dto, ct);
            var request = await LoadAsync(requestId, ct);

            // References can still be corrected after the itinerary is recorded, but not before approval.
            if (request.Status is not (RequestStatus.Approved or RequestStatus.ItineraryRecorded))
                throw new BusinessRuleException($"Bookings can only be recorded for approved requests. This request is {request.Status}.");

            var segment = request.Segments.FirstOrDefault(s => s.Id == segmentId)
                ?? throw new NotFoundException($"Segment {segmentId} was not found on request {requestId}.");

            segment.BookingReference = dto.BookingReference.Trim();

            await requests.SaveChangesAsync(ct);
            return request.ToDto();
        }

        public async Task<TravelRequestDto> MarkItineraryRecordedAsync(int requestId, CancellationToken ct = default)
        {
            var request = await LoadAsync(requestId, ct);

            if (request.Status != RequestStatus.Approved)
                throw new BusinessRuleException($"Only Approved requests can be marked as recorded. This request is {request.Status}.");

            var missing = request.Segments.Count(s => string.IsNullOrWhiteSpace(s.BookingReference));
            if (missing > 0)
                throw new BusinessRuleException(
                    $"{missing} segment(s) still need a booking reference. Enter N/A where nothing was booked.");

            request.Status = RequestStatus.ItineraryRecorded;
            await requests.SaveChangesAsync(ct);

            await NotifyRequesterAsync(request, "Your itinerary has been booked and recorded by the travel desk.", ct);
            return request.ToDto();
        }

        public async Task<TravelRequestDto> CompleteAsync(int requestId, CancellationToken ct = default)
        {
            var request = await LoadAsync(requestId, ct);

            if (request.Status != RequestStatus.ItineraryRecorded)
                throw new BusinessRuleException($"Only requests with a recorded itinerary can be completed. This request is {request.Status}.");

            var today = time.GetUtcNow().UtcDateTime.Date;
            if (request.EndDate.Date > today)
                throw new BusinessRuleException($"The trip has not ended yet (it ends on {request.EndDate:yyyy-MM-dd}).");

            request.Status = RequestStatus.Completed;
            await requests.SaveChangesAsync(ct);
            return request.ToDto();
        }

        // ------------------------------------------------------------ helpers

        private async Task<TravelRequest> LoadAsync(int requestId, CancellationToken ct) =>
            await requests.GetByIdAsync(requestId, ct)
                ?? throw new NotFoundException($"Travel request {requestId} was not found.");

        // Notification problems must never fail a business operation.
        private async Task NotifyRequesterAsync(TravelRequest request, string message, CancellationToken ct)
        {
            try
            {
                var requester = await employees.GetByIdAsync(request.EmployeeId, ct);
                if (requester is not null) await notifications.RequestEventAsync(requester, request, message, ct);
            }
            catch { }
        }
    }
}
