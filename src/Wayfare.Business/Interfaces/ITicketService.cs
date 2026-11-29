using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;

namespace Wayfare.Business.Interfaces
{
    public interface ITicketService
    {
        Task<TicketDto> CreateAsync(int employeeId, TicketCreateDto dto, CancellationToken ct = default);
        Task<TicketDto> GetAsync(int employeeId, bool isStaff, int id, CancellationToken ct = default);
        Task<PagedResult<TicketSummaryDto>> GetMineAsync(int employeeId, TicketQuery query, CancellationToken ct = default);
        Task<PagedResult<TicketSummaryDto>> GetQueueAsync(int employeeId, TicketQuery query, CancellationToken ct = default);
        Task<TicketDto> AddCommentAsync(int employeeId, bool isStaff, int id, TicketCommentCreateDto dto, CancellationToken ct = default);
        Task<TicketDto> AssignAsync(int staffEmployeeId, int id, TicketAssignDto dto, CancellationToken ct = default);
        Task<TicketDto> ChangeStatusAsync(int employeeId, bool isStaff, int id, TicketStatusDto dto, CancellationToken ct = default);
        Task<List<AssigneeDto>> GetAssigneesAsync(CancellationToken ct = default);
    }
}
