using FluentValidation;
using Moq;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Business.Services;
using Wayfare.Business.Validators;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class TravelDeskServiceTests
    {
        private const int OwnerId = 10;
        private static readonly DateTimeOffset Now = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

        private readonly Mock<ITravelRequestRepository> _requests = new();
        private readonly Mock<IEmployeeRepository> _employees = new();
        private readonly Mock<INotificationService> _notifications = new();
        private readonly TravelDeskService _sut;

        public TravelDeskServiceTests()
        {
            _sut = new TravelDeskService(_requests.Object, _employees.Object, _notifications.Object,
                new BookingRecordValidator(), new FixedTimeProvider(Now));

            _employees.Setup(e => e.GetByIdAsync(OwnerId, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee { Id = OwnerId, Email = "employee@wayfare.local" });
        }

        // ---------- helpers ----------

        private TravelRequest Trip(RequestStatus status, params ItinerarySegment[] segments)
        {
            var request = new TravelRequest
            {
                Id = 1,
                EmployeeId = OwnerId,
                RequestNumber = "TR-2026-000001",
                Status = status,
                StartDate = new DateTime(2026, 11, 20),
                EndDate = new DateTime(2026, 11, 24),
                RowVersion = new byte[8]
            };
            foreach (var segment in segments) request.Segments.Add(segment);

            _requests.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(request);
            return request;
        }

        private static ItinerarySegment Segment(int id, string? reference = null) => new()
        {
            Id = id,
            Mode = TravelMode.Flight,
            Origin = "Ahmedabad",
            Destination = "Mumbai",
            BookingReference = reference
        };

        private static BookingRecordDto Ref(string value) => new() { BookingReference = value };

        // ====================================================== queue

        [Fact]
        public async Task Queue_DefaultsToApprovedRequests()
        {
            _requests.Setup(r => r.GetByStatusAsync(RequestStatus.Approved, 1, 10, It.IsAny<CancellationToken>()))
                     .ReturnsAsync((new List<TravelRequest>(), 0));

            await _sut.GetQueueAsync(new TravelRequestQuery(), default);

            _requests.Verify(r => r.GetByStatusAsync(RequestStatus.Approved, 1, 10, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Queue_RejectsStatusesTheDeskDoesNotHandle()
        {
            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.GetQueueAsync(new TravelRequestQuery { Status = RequestStatus.Draft }, default));
        }

        // ====================================================== recording bookings

        [Fact]
        public async Task RecordBooking_SetsTheReferenceOnTheSegment()
        {
            var request = Trip(RequestStatus.Approved, Segment(5));

            var dto = await _sut.RecordBookingAsync(1, 5, Ref("  PNR-AB12CD "), default);

            Assert.Equal("PNR-AB12CD", request.Segments.Single().BookingReference);
            Assert.Equal("PNR-AB12CD", dto.Segments.Single().BookingReference);
            _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task RecordBooking_WhenRequestNotApproved_IsRejected()
        {
            Trip(RequestStatus.InApproval, Segment(5));

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.RecordBookingAsync(1, 5, Ref("PNR"), default));
        }

        [Fact]
        public async Task RecordBooking_UnknownSegment_ThrowsNotFound()
        {
            Trip(RequestStatus.Approved, Segment(5));

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.RecordBookingAsync(1, 99, Ref("PNR"), default));
        }

        [Fact]
        public async Task RecordBooking_EmptyReference_FailsValidation()
        {
            Trip(RequestStatus.Approved, Segment(5));

            await Assert.ThrowsAsync<ValidationException>(() => _sut.RecordBookingAsync(1, 5, Ref(""), default));
        }

        // ====================================================== mark recorded

        [Fact]
        public async Task MarkRecorded_WithSegmentsMissingReferences_IsRejected()
        {
            Trip(RequestStatus.Approved, Segment(1, "PNR-1"), Segment(2));

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.MarkItineraryRecordedAsync(1, default));
            _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task MarkRecorded_WhenEverySegmentIsBooked_SetsStatusAndNotifiesRequester()
        {
            var request = Trip(RequestStatus.Approved, Segment(1, "PNR-1"), Segment(2, "N/A"));

            var dto = await _sut.MarkItineraryRecordedAsync(1, default);

            Assert.Equal(RequestStatus.ItineraryRecorded, request.Status);
            Assert.Equal(RequestStatus.ItineraryRecorded, dto.Status);
            _notifications.Verify(n => n.RequestEventAsync(
                It.Is<Employee>(e => e.Id == OwnerId), It.IsAny<TravelRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task MarkRecorded_WhenNotApproved_IsRejected()
        {
            Trip(RequestStatus.InApproval, Segment(1, "PNR-1"));

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.MarkItineraryRecordedAsync(1, default));
        }

        [Fact]
        public async Task MarkRecorded_NotificationFailure_DoesNotFailTheOperation()
        {
            Trip(RequestStatus.Approved, Segment(1, "PNR-1"));
            _notifications.Setup(n => n.RequestEventAsync(
                    It.IsAny<Employee>(), It.IsAny<TravelRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                          .ThrowsAsync(new InvalidOperationException("SMTP down"));

            var dto = await _sut.MarkItineraryRecordedAsync(1, default);

            Assert.Equal(RequestStatus.ItineraryRecorded, dto.Status);
        }

        // ====================================================== complete

        [Fact]
        public async Task Complete_AfterTheTripEnded_SetsCompleted()
        {
            var request = Trip(RequestStatus.ItineraryRecorded, Segment(1, "PNR-1"));   // trip ended 24 Nov, today is 26 Nov

            var dto = await _sut.CompleteAsync(1, default);

            Assert.Equal(RequestStatus.Completed, request.Status);
            Assert.Equal(RequestStatus.Completed, dto.Status);
        }

        [Fact]
        public async Task Complete_BeforeTheTripEnds_IsRejected()
        {
            var request = Trip(RequestStatus.ItineraryRecorded, Segment(1, "PNR-1"));
            request.EndDate = new DateTime(2026, 12, 22);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CompleteAsync(1, default));
        }

        [Fact]
        public async Task Complete_WhenItineraryNotRecorded_IsRejected()
        {
            Trip(RequestStatus.Approved, Segment(1, "PNR-1"));

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CompleteAsync(1, default));
        }
    }
}
