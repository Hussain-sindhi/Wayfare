using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class TicketService(
        ITicketRepository tickets,
        ITravelRequestRepository travelRequests,
        IEmployeeRepository employees,
        IValidator<TicketCreateDto> createValidator,
        IValidator<TicketCommentCreateDto> commentValidator,
        IValidator<TicketAssignDto> assignValidator,
        IValidator<TicketStatusDto> statusValidator,
        TimeProvider time) : ITicketService
    {
        // Closed is final. Staff can move a ticket along these paths.
        private static readonly Dictionary<TicketStatus, TicketStatus[]> Transitions = new()
        {
            [TicketStatus.Open] = [TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.Closed],
            [TicketStatus.InProgress] = [TicketStatus.Resolved, TicketStatus.Closed],
            [TicketStatus.Resolved] = [TicketStatus.InProgress, TicketStatus.Closed],
            [TicketStatus.Closed] = []
        };

        public async Task<TicketDto> CreateAsync(int employeeId, TicketCreateDto dto, CancellationToken ct = default)
        {
            await createValidator.ValidateAndThrowAsync(dto, ct);

            if (dto.TravelRequestId is { } requestId)
            {
                var request = await travelRequests.GetByIdAsync(requestId, ct)
                    ?? throw new NotFoundException($"Travel request {requestId} was not found.");
                if (request.EmployeeId != employeeId)
                    throw new ForbiddenException("You can only link a ticket to your own travel request.");
            }

            var sequence = await tickets.NextTicketSequenceAsync(ct);
            var ticket = new SupportTicket
            {
                TicketNumber = $"{NumberPrefixes.Ticket}-{time.GetUtcNow().Year}-{sequence:D6}",
                RaisedById = employeeId,
                TravelRequestId = dto.TravelRequestId,
                Subject = dto.Subject.Trim(),
                Description = dto.Description.Trim(),
                Status = TicketStatus.Open
            };

            await tickets.AddAsync(ticket, ct);
            await tickets.SaveChangesAsync(ct);

            var saved = await tickets.GetByIdAsync(ticket.Id, ct) ?? ticket;
            return saved.ToDto();
        }

        public async Task<TicketDto> GetAsync(int employeeId, bool isStaff, int id, CancellationToken ct = default)
        {
            var ticket = await LoadAsync(id, ct);
            EnsureCanView(ticket, employeeId, isStaff);
            return ticket.ToDto();
        }

        public async Task<PagedResult<TicketSummaryDto>> GetMineAsync(int employeeId, TicketQuery query, CancellationToken ct = default)
        {
            var (page, pageSize) = Paging(query);
            var (items, total) = await tickets.GetMineAsync(employeeId, query.Status, page, pageSize, ct);
            return ToPage(items, page, pageSize, total);
        }

        public async Task<PagedResult<TicketSummaryDto>> GetQueueAsync(int employeeId, TicketQuery query, CancellationToken ct = default)
        {
            var (page, pageSize) = Paging(query);
            var assignedTo = query.AssignedToMe ? employeeId : (int?)null;
            var (items, total) = await tickets.GetQueueAsync(query.Status, query.UnassignedOnly, assignedTo, page, pageSize, ct);
            return ToPage(items, page, pageSize, total);
        }

        public async Task<TicketDto> AddCommentAsync(int employeeId, bool isStaff, int id, TicketCommentCreateDto dto, CancellationToken ct = default)
        {
            await commentValidator.ValidateAndThrowAsync(dto, ct);
            var ticket = await LoadAsync(id, ct);
            EnsureCanView(ticket, employeeId, isStaff);

            if (ticket.Status == TicketStatus.Closed)
                throw new BusinessRuleException("This ticket is closed and cannot take new comments.");

            ticket.Comments.Add(new TicketComment { AuthorId = employeeId, Body = dto.Body.Trim() });
            await tickets.SaveChangesAsync(ct);

            var saved = await tickets.GetByIdAsync(id, ct) ?? ticket;
            return saved.ToDto();
        }

        public async Task<TicketDto> AssignAsync(int staffEmployeeId, int id, TicketAssignDto dto, CancellationToken ct = default)
        {
            await assignValidator.ValidateAndThrowAsync(dto, ct);
            var ticket = await LoadAsync(id, ct);

            if (ticket.Status == TicketStatus.Closed)
                throw new BusinessRuleException("A closed ticket cannot be reassigned.");

            var deskMembers = await employees.GetActiveInRoleAsync(Roles.TravelDesk, ct);
            if (deskMembers.All(e => e.Id != dto.AssigneeId))
                throw new BusinessRuleException("The assignee must be an active member of the travel desk.");

            ticket.AssignedToId = dto.AssigneeId;
            if (ticket.Status == TicketStatus.Open) ticket.Status = TicketStatus.InProgress;

            await tickets.SaveChangesAsync(ct);

            var saved = await tickets.GetByIdAsync(id, ct) ?? ticket;
            return saved.ToDto();
        }

        public async Task<TicketDto> ChangeStatusAsync(int employeeId, bool isStaff, int id, TicketStatusDto dto, CancellationToken ct = default)
        {
            await statusValidator.ValidateAndThrowAsync(dto, ct);
            var ticket = await LoadAsync(id, ct);
            EnsureCanView(ticket, employeeId, isStaff);

            // The person who raised a ticket can only close it.
            if (!isStaff && dto.Status != TicketStatus.Closed)
                throw new ForbiddenException("You can only close your own ticket. The travel desk handles other status changes.");

            if (!Transitions[ticket.Status].Contains(dto.Status))
                throw new BusinessRuleException($"A ticket that is {ticket.Status} cannot move to {dto.Status}.");

            ticket.Status = dto.Status;
            await tickets.SaveChangesAsync(ct);

            var saved = await tickets.GetByIdAsync(id, ct) ?? ticket;
            return saved.ToDto();
        }

        public async Task<List<AssigneeDto>> GetAssigneesAsync(CancellationToken ct = default) =>
            (await employees.GetActiveInRoleAsync(Roles.TravelDesk, ct))
                .Select(e => new AssigneeDto { Id = e.Id, FullName = e.FullName, Email = e.Email })
                .ToList();

        // ------------------------------------------------------------ helpers

        private async Task<SupportTicket> LoadAsync(int id, CancellationToken ct) =>
            await tickets.GetByIdAsync(id, ct) ?? throw new NotFoundException($"Ticket {id} was not found.");

        private static void EnsureCanView(SupportTicket ticket, int employeeId, bool isStaff)
        {
            if (isStaff || ticket.RaisedById == employeeId || ticket.AssignedToId == employeeId) return;
            throw new ForbiddenException("You do not have access to this ticket.");
        }

        private static (int Page, int PageSize) Paging(TicketQuery query) =>
            (Math.Max(1, query.Page), Math.Clamp(query.PageSize, 1, Limits.MaxPageSize));

        private static PagedResult<TicketSummaryDto> ToPage(List<SupportTicket> items, int page, int pageSize, int total) => new()
        {
            Items = items.Select(t => t.ToSummary()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }
}
