using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Business.Interfaces
{
    public interface IClaimWorkflowService
    {
        Task<ExpenseClaimDto> SubmitAsync(int employeeId, int claimId, CancellationToken ct = default);
        Task<ClaimDecisionResultDto> DecideStepAsync(int employeeId, int stepId, ApprovalDecideDto dto, CancellationToken ct = default);
        Task<List<PendingClaimApprovalDto>> GetPendingAsync(int employeeId, CancellationToken ct = default);

        // Finance only (enforced by the controller's role check).
        Task<PagedResult<ExpenseClaimDto>> GetFinanceQueueAsync(ExpenseClaimQuery query, CancellationToken ct = default);
        Task<ExpenseClaimDto> FinanceDecideAsync(int financeEmployeeId, int claimId, ApprovalDecideDto dto, CancellationToken ct = default);
        Task<ExpenseClaimDto> PayAsync(int financeEmployeeId, int claimId, PayClaimDto dto, CancellationToken ct = default);
    }
}
