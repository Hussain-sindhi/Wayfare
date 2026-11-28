using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Business.Interfaces
{
    public interface IExpenseClaimService
    {

        Task<ExpenseClaimDto> CreateAsync(int employeeId, ExpenseClaimCreateDto dto, CancellationToken ct = default);
        Task<ExpenseClaimDto> GetAsync(int employeeId, bool canViewAll, int claimId, CancellationToken ct = default);
        Task<PagedResult<ExpenseClaimDto>> GetMineAsync(int employeeId, ExpenseClaimQuery query, CancellationToken ct = default);
        Task<ExpenseClaimDto> AddItemAsync(int employeeId, int claimId, ExpenseItemSaveDto dto, ReceiptUpload? receipt, CancellationToken ct = default);
        Task<ExpenseClaimDto> RemoveItemAsync(int employeeId, int claimId, int itemId, CancellationToken ct = default);
        Task<ReceiptFileDto> GetReceiptAsync(int employeeId, bool canViewAll, int claimId, int itemId, CancellationToken ct = default);
    }
}
