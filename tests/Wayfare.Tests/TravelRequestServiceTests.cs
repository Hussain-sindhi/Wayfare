using System;
using System.Collections.Generic;
using System.Text;
using Moq;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Services;
using Wayfare.Business.Validators;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class TravelRequestServiceTests
    {
        private const int OwnerId = 10;

        private readonly Mock<ITravelRequestRepository> _repo = new();
        private readonly TravelRequestService _sut;

        public TravelRequestServiceTests()
        {
            _sut = new TravelRequestService(
                _repo.Object,
                new TravelRequestSaveValidator(),
                new TravelRequestUpdateValidator(),
                new ItinerarySegmentSaveValidator());
        }

        private static TravelRequestSaveDto ValidSave() => new()
        {
            Purpose = "Client workshop",
            FromCity = "Ahmedabad",
            ToCity = "Mumbai",
            StartDate = new DateTime(2026, 12, 10),
            EndDate = new DateTime(2026, 12, 12),
            Currency = "INR",
            AdvanceRequested = 0
        };

        private static TravelRequestUpdateDto ValidUpdate() => new()
        {
            Purpose = "Updated purpose",
            FromCity = "Ahmedabad",
            ToCity = "Mumbai",
            StartDate = new DateTime(2026, 12, 10),
            EndDate = new DateTime(2026, 12, 12),
            Currency = "INR",
            AdvanceRequested = 0,
            RowVersion = Convert.ToBase64String(new byte[8])
        };

        private static ItinerarySegmentSaveDto Segment(decimal cost) => new()
        {
            Mode = TravelMode.Flight,
            Origin = "Ahmedabad",
            Destination = "Mumbai",
            DepartureAt = new DateTime(2026, 12, 10, 8, 0, 0),
            ArrivalAt = new DateTime(2026, 12, 10, 9, 30, 0),
            TravelClass = FlightClass.Economy,
            EstimatedCost = cost
        };

        private static TravelRequest Existing(RequestStatus status = RequestStatus.Draft) => new()
        {
            Id = 1,
            EmployeeId = OwnerId,
            RequestNumber = "TR-2026-000001",
            Status = status,
            Purpose = "Client workshop",
            FromCity = "Ahmedabad",
            ToCity = "Mumbai",
            StartDate = new DateTime(2026, 12, 10),
            EndDate = new DateTime(2026, 12, 12),
            Currency = "INR",
            RowVersion = new byte[8]
        };

        [Fact]
        public async Task Create_SetsDraftStatusAndFormatsRequestNumber()
        {
            _repo.Setup(r => r.NextRequestSequenceAsync(It.IsAny<CancellationToken>())).ReturnsAsync(123L);

            var dto = await _sut.CreateAsync(OwnerId, ValidSave(), default);

            Assert.Equal(RequestStatus.Draft, dto.Status);
            Assert.Equal($"TR-{DateTime.UtcNow.Year}-000123", dto.RequestNumber);
            Assert.Equal(OwnerId, dto.EmployeeId);
            _repo.Verify(r => r.AddAsync(It.IsAny<TravelRequest>(), It.IsAny<CancellationToken>()), Times.Once);
            _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }


        [Fact]
        public async Task AddSegment_RecalculatesEstimatedCost()
        {
            var request = Existing();
            _repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(request);

            await _sut.AddSegmentAsync(OwnerId, 1, Segment(6500), default);
            var dto = await _sut.AddSegmentAsync(OwnerId, 1, Segment(4000), default);

            Assert.Equal(10500m, dto.EstimatedCost);
            Assert.Equal(2, dto.Segments.Count);
        }


        [Fact]
        public async Task Update_ByAnotherEmployee_IsForbidden()
        {
            _repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(Existing());

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.UpdateAsync(99, 1, ValidUpdate(), default));
        }


        [Fact]
        public async Task Update_WhenNotDraft_IsRejected()
        {
            _repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(Existing(RequestStatus.InApproval));

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(OwnerId, 1, ValidUpdate(), default));
            _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }


        [Fact]
        public async Task Get_UnknownId_ThrowsNotFound()
        {
            _repo.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync((TravelRequest?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetAsync(OwnerId, 5, default));
        }
    }
}
