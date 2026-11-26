using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;

namespace Wayfare.Business.Interfaces
{
    public interface IApprovalService
    {
        Task<TravelRequestDto> SubmitAsync(int employeeId, int requestId, CancellationToken ct = default);
        Task<TravelRequestDto> CancelAsync(int employeeId, int requestId, CancellationToken ct = default);
        Task<ApprovalDecisionResultDto> DecideAsync(int employeeId, int stepId, ApprovalDecideDto dto, CancellationToken ct = default);
        Task<List<PendingApprovalDto>> GetPendingAsync(int employeeId, CancellationToken ct = default);
    }
}
