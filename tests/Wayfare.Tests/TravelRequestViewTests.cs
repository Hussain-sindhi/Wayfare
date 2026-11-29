using Moq;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Services;
using Wayfare.Business.Validators;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class TravelRequestViewTests
    {
        private const int OwnerId = 10, ManagerId = 3, HeadId = 2, Stranger = 99;

        private readonly Mock<ITravelRequestRepository> _repo = new();
        private readonly TravelRequestService _sut;

        public TravelRequestViewTests() =>
            _sut = new TravelRequestService(_repo.Object, new TravelRequestSaveValidator(),
                new TravelRequestUpdateValidator(), new ItinerarySegmentSaveValidator());

        private TravelRequest Request(RequestStatus status = RequestStatus.InApproval)
        {
            var request = new TravelRequest
            {
                Id = 1,
                EmployeeId = OwnerId,
                RequestNumber = "TR-2026-000001",
                Status = status,
                RowVersion = new byte[8],
                Employee = new Employee
                {
                    Id = OwnerId,
                    FullName = "Evan",
                    ManagerId = ManagerId,
                    Department = new Department { HeadEmployeeId = HeadId }
                }
            };
            _repo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(request);
            return request;
        }

        [Fact]
        public async Task Owner_CanViewTheirOwnDraft()
        {
            Request(RequestStatus.Draft);

            var dto = await _sut.GetForViewerAsync(OwnerId, false, 1, default);

            Assert.Equal(1, dto.Id);
            Assert.Equal("Evan", dto.EmployeeName);
        }

        [Fact]
        public async Task Draft_IsHiddenFromEveryoneElse_EvenWithViewAll()
        {
            Request(RequestStatus.Draft);

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.GetForViewerAsync(Stranger, true, 1, default));
        }

        [Fact]
        public async Task Stranger_IsForbidden()
        {
            Request();

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.GetForViewerAsync(Stranger, false, 1, default));
        }

        [Fact]
        public async Task AssignedApprover_CanView()
        {
            var request = Request();
            request.ApprovalSteps.Add(new ApprovalStep { Id = 1, Sequence = 1, ApproverId = 50 });

            var dto = await _sut.GetForViewerAsync(50, false, 1, default);

            Assert.Equal(1, dto.Id);
        }

        [Fact]
        public async Task Delegate_CanView()
        {
            var request = Request();
            request.ApprovalSteps.Add(new ApprovalStep { Id = 1, Sequence = 1, ApproverId = 50, DelegatedToId = 51 });

            var dto = await _sut.GetForViewerAsync(51, false, 1, default);

            Assert.Equal(1, dto.Id);
        }

        [Fact]
        public async Task DirectManager_CanView()
        {
            Request();

            var dto = await _sut.GetForViewerAsync(ManagerId, false, 1, default);

            Assert.Equal(1, dto.Id);
        }

        [Fact]
        public async Task DepartmentHead_CanView()
        {
            Request();

            var dto = await _sut.GetForViewerAsync(HeadId, false, 1, default);

            Assert.Equal(1, dto.Id);
        }

        [Fact]
        public async Task ViewAllRole_CanViewNonDraft()
        {
            Request(RequestStatus.Approved);

            var dto = await _sut.GetForViewerAsync(Stranger, true, 1, default);

            Assert.Equal(1, dto.Id);
        }

        [Fact]
        public async Task UnknownRequest_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetForViewerAsync(OwnerId, false, 5, default));
        }

        [Fact]
        public async Task Team_PagingIsClamped()
        {
            _repo.Setup(r => r.GetTeamAsync(ManagerId, null, 1, Limits.MaxPageSize, It.IsAny<CancellationToken>()))
                 .ReturnsAsync((new List<TravelRequest>(), 0));

            var result = await _sut.GetTeamAsync(ManagerId, new TravelRequestQuery { Page = -2, PageSize = 999 }, default);

            Assert.Equal(1, result.Page);
            Assert.Equal(Limits.MaxPageSize, result.PageSize);
        }
    }
}
