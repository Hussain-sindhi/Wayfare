using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;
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
    public class TicketServiceTests
    {
        private const int RaiserId = 10, DeskId = 20;
        private static readonly DateTimeOffset Now = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

        private readonly Mock<ITicketRepository> _tickets = new();
        private readonly Mock<ITravelRequestRepository> _travel = new();
        private readonly Mock<IEmployeeRepository> _employees = new();
        private readonly TicketService _sut;

        public TicketServiceTests()
        {
            _sut = new TicketService(
                _tickets.Object, _travel.Object, _employees.Object,
                new TicketCreateValidator(), new TicketCommentValidator(),
                new TicketAssignValidator(), new TicketStatusValidator(),
                new FixedTimeProvider(Now));

            _employees.Setup(e => e.GetActiveInRoleAsync(Roles.TravelDesk, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new List<Employee> { new() { Id = DeskId, FullName = "Tara", Email = "traveldesk@wayfare.local" } });
        }

        private SupportTicket Ticket(TicketStatus status = TicketStatus.Open)
        {
            var ticket = new SupportTicket
            {
                Id = 1,
                TicketNumber = "TK-2026-000001",
                RaisedById = RaiserId,
                Status = status,
                Subject = "Rebook flight",
                Description = "Meeting moved",
                RowVersion = new byte[8]
            };
            _tickets.Setup(t => t.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ticket);
            return ticket;
        }

        private static TicketCreateDto NewTicket() => new() { Subject = "Rebook flight", Description = "Meeting moved" };

        // ====================================================== create

        [Fact]
        public async Task Create_FormatsNumberAndStartsOpen()
        {
            _tickets.Setup(t => t.NextTicketSequenceAsync(It.IsAny<CancellationToken>())).ReturnsAsync(42L);

            var dto = await _sut.CreateAsync(RaiserId, NewTicket(), default);

            Assert.Equal("TK-2026-000042", dto.TicketNumber);
            Assert.Equal(TicketStatus.Open, dto.Status);
            Assert.Equal(RaiserId, dto.RaisedById);
        }

        [Fact]
        public async Task Create_LinkedToSomeoneElsesRequest_IsForbidden()
        {
            _travel.Setup(t => t.GetByIdAsync(7, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new TravelRequest { Id = 7, EmployeeId = 99 });
            var dto = NewTicket();
            dto.TravelRequestId = 7;

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.CreateAsync(RaiserId, dto, default));
        }

        [Fact]
        public async Task Create_LinkedRequestNotFound_ThrowsNotFound()
        {
            var dto = NewTicket();
            dto.TravelRequestId = 7;

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(RaiserId, dto, default));
        }

        [Fact]
        public async Task Create_EmptySubject_FailsValidation()
        {
            var dto = NewTicket();
            dto.Subject = "";

            await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(RaiserId, dto, default));
        }

        // ====================================================== read

        [Fact]
        public async Task Get_ByUnrelatedEmployee_IsForbidden()
        {
            Ticket();
            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.GetAsync(99, false, 1, default));
        }

        [Fact]
        public async Task Get_ByStaff_IsAllowed()
        {
            Ticket();
            var dto = await _sut.GetAsync(DeskId, true, 1, default);
            Assert.Equal(1, dto.Id);
        }

        // ====================================================== comments

        [Fact]
        public async Task AddComment_ByRaiser_IsAdded()
        {
            Ticket();

            var dto = await _sut.AddCommentAsync(RaiserId, false, 1, new TicketCommentCreateDto { Body = "Any update?" }, default);

            var comment = Assert.Single(dto.Comments);
            Assert.Equal("Any update?", comment.Body);
            Assert.Equal(RaiserId, comment.AuthorId);
            _tickets.Verify(t => t.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task AddComment_OnClosedTicket_IsRejected()
        {
            Ticket(TicketStatus.Closed);

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.AddCommentAsync(RaiserId, false, 1, new TicketCommentCreateDto { Body = "Hello" }, default));
        }

        [Fact]
        public async Task AddComment_ByUnrelatedEmployee_IsForbidden()
        {
            Ticket();

            await Assert.ThrowsAsync<ForbiddenException>(
                () => _sut.AddCommentAsync(99, false, 1, new TicketCommentCreateDto { Body = "Hello" }, default));
        }

        // ====================================================== assignment

        [Fact]
        public async Task Assign_ToTravelDeskMember_SetsAssigneeAndMovesToInProgress()
        {
            var ticket = Ticket();

            var dto = await _sut.AssignAsync(DeskId, 1, new TicketAssignDto { AssigneeId = DeskId }, default);

            Assert.Equal(DeskId, ticket.AssignedToId);
            Assert.Equal(TicketStatus.InProgress, dto.Status);
        }

        [Fact]
        public async Task Assign_ToSomeoneOutsideTheTravelDesk_IsRejected()
        {
            Ticket();

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.AssignAsync(DeskId, 1, new TicketAssignDto { AssigneeId = 99 }, default));
            _tickets.Verify(t => t.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Assign_ClosedTicket_IsRejected()
        {
            Ticket(TicketStatus.Closed);

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.AssignAsync(DeskId, 1, new TicketAssignDto { AssigneeId = DeskId }, default));
        }

        // ====================================================== status

        [Fact]
        public async Task ChangeStatus_StaffCanResolve()
        {
            Ticket(TicketStatus.InProgress);

            var dto = await _sut.ChangeStatusAsync(DeskId, true, 1, new TicketStatusDto { Status = TicketStatus.Resolved }, default);

            Assert.Equal(TicketStatus.Resolved, dto.Status);
        }

        [Fact]
        public async Task ChangeStatus_RaiserCannotResolve()
        {
            Ticket(TicketStatus.InProgress);

            await Assert.ThrowsAsync<ForbiddenException>(
                () => _sut.ChangeStatusAsync(RaiserId, false, 1, new TicketStatusDto { Status = TicketStatus.Resolved }, default));
        }

        [Fact]
        public async Task ChangeStatus_RaiserCanClose()
        {
            Ticket(TicketStatus.Resolved);

            var dto = await _sut.ChangeStatusAsync(RaiserId, false, 1, new TicketStatusDto { Status = TicketStatus.Closed }, default);

            Assert.Equal(TicketStatus.Closed, dto.Status);
        }

        [Fact]
        public async Task ChangeStatus_FromClosed_IsRejected()
        {
            Ticket(TicketStatus.Closed);

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.ChangeStatusAsync(DeskId, true, 1, new TicketStatusDto { Status = TicketStatus.InProgress }, default));
        }
    }
}
