using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;

namespace Wayfare.Business.Interfaces
{
    public interface ITravelRequestService
    {
        Task<TravelRequestDto> CreateAsync(int EmployeeId, TravelRequestSaveDto dto, CancellationToken ct = default);
        Task<TravelRequestDto> GetAsync(int EmployeeId, int id, CancellationToken ct = default);
        Task<TravelRequestDto> UpdateAsync(int EmployeeId,int id, TravelRequestUpdateDto dto, CancellationToken ct = default);
        Task<TravelRequestDto> AddSegmentAsync(int EmployeeId, int id, ItinerarySegmentSaveDto dto, CancellationToken ct = default);
        Task<TravelRequestDto> RemoveSegmentAsync(int EmployeeId, int id, int segmentId, CancellationToken ct = default);
        Task<PagedResult<TravelRequestDto>> GetMineAsync(int EmployeeId, TravelRequestQuery query, CancellationToken ct = default);

        // Owner, assigned approvers/delegates, the requester's manager or department head, and canViewAll roles.
        // Drafts are visible to the owner only.
        Task<TravelRequestDto> GetForViewerAsync(int viewerId, bool canViewAll, int id, CancellationToken ct = default);

        Task<PagedResult<TravelRequestDto>> GetTeamAsync(int viewerId, TravelRequestQuery query, CancellationToken ct = default);
    }
}
