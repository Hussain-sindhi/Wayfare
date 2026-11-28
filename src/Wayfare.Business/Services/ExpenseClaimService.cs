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
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Business.Services
{
    public class ExpenseClaimService(
    IExpenseClaimRepository claims,
    ITravelRequestRepository travelRequests,
    IEmployeeRepository employees,
    IExchangeRateRepository rates,
    IPolicyService policyService,
    IFileStorage storage,
    IValidator<ExpenseItemSaveDto> itemValidator,
    TimeProvider time) : IExpenseClaimService
    {
        private static readonly RequestStatus[] ClaimableStatuses =
            { RequestStatus.Approved, RequestStatus.ItineraryRecorded, RequestStatus.Completed };

        // ------------------------------------------------------------ create / read

        public async Task<ExpenseClaimDto> CreateAsync(int employeeId, ExpenseClaimCreateDto dto, CancellationToken ct = default)
        {
            var request = await travelRequests.GetByIdAsync(dto.TravelRequestId, ct)
                ?? throw new NotFoundException($"Travel request {dto.TravelRequestId} was not found.");

            if (request.EmployeeId != employeeId)
                throw new ForbiddenException("You can only claim expenses for your own trips.");
            if (!ClaimableStatuses.Contains(request.Status))
                throw new BusinessRuleException($"Expenses can only be claimed for an approved trip. This request is {request.Status}.");
            if (await claims.HasActiveClaimAsync(request.Id, ct))
                throw new BusinessRuleException("This trip already has an expense claim.");

            var sequence = await claims.NextClaimSequenceAsync(ct);
            var claim = new ExpenseClaim
            {
                ClaimNumber = $"{NumberPrefixes.ExpenseClaim}-{time.GetUtcNow().Year}-{sequence:D6}",
                TravelRequestId = request.Id,
                EmployeeId = employeeId,
                Status = ClaimStatus.Draft,
                TotalAmount = 0m,
                AdvanceAdjusted = request.AdvanceRequested
            };

            await claims.AddAsync(claim, ct);
            await claims.SaveChangesAsync(ct);

            var saved = await claims.GetByIdAsync(claim.Id, ct) ?? claim;
            return saved.ToDto();
        }

        public async Task<ExpenseClaimDto> GetAsync(int employeeId, bool canViewAll, int claimId, CancellationToken ct = default)
        {
            var claim = await claims.GetByIdAsync(claimId, ct)
                ?? throw new NotFoundException($"Expense claim {claimId} was not found.");

            EnsureCanView(claim, employeeId, canViewAll);
            return claim.ToDto();
        }

        public async Task<PagedResult<ExpenseClaimDto>> GetMineAsync(int employeeId, ExpenseClaimQuery query, CancellationToken ct = default)
        {
            var page = Math.Max(1, query.Page);
            var pageSize = Math.Clamp(query.PageSize, 1, Limits.MaxPageSize);

            var (items, total) = await claims.GetMineAsync(employeeId, query.Status, page, pageSize, ct);

            return new PagedResult<ExpenseClaimDto>
            {
                Items = items.Select(c => c.ToDto()).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = total
            };
        }

        // ---------------------------- items -------------------------------- 

        public async Task<ExpenseClaimDto> AddItemAsync(
            int employeeId, int claimId, ExpenseItemSaveDto dto, ReceiptUpload? receipt, CancellationToken ct = default)
        {
            await itemValidator.ValidateAndThrowAsync(dto, ct);
            var claim = await LoadEditableAsync(employeeId, claimId, ct);

            if (claim.Items.Count >= Limits.MaxItemsPerClaim)
                throw new BusinessRuleException($"A claim can have at most {Limits.MaxItemsPerClaim} items.");

            var today = time.GetUtcNow().UtcDateTime.Date;
            var date = dto.ExpenseDate.Date;
            if (date > today)
                throw new BusinessRuleException("The expense date cannot be in the future.");

            var earliest = (claim.TravelRequest?.StartDate.Date ?? today).AddDays(-Limits.ExpenseDateLookbackDays);
            if (date < earliest)
                throw new BusinessRuleException(
                    $"The expense date is more than {Limits.ExpenseDateLookbackDays} days before the trip started.");

            var rate = await ResolveRateAsync(dto.Currency, ct);
            var extension = receipt is null ? null : ValidateReceipt(receipt);

            var item = new ExpenseItem
            {
                Category = dto.Category,
                ExpenseDate = date,
                Amount = dto.Amount,
                Currency = dto.Currency,
                ExchangeRate = rate,
                Vendor = dto.Vendor?.Trim(),
                Description = dto.Description?.Trim()
            };
            claim.Items.Add(item);

            // Can throw (for example no policy for the grade) so it runs before anything is written to disk.
            await RefreshAsync(claim, ct);

            string? key = null;
            try
            {
                if (receipt is not null)
                {
                    key = await storage.SaveAsync($"claims/{claim.Id}", extension!, receipt.Content, ct);
                    item.ReceiptPath = key;
                }
                await claims.SaveChangesAsync(ct);
            }
            catch
            {
                // Don't leave an orphan file behind when the database save fails.
                if (key is not null) await storage.DeleteAsync(key, CancellationToken.None);
                throw;
            }

            return claim.ToDto();
        }

        public async Task<ExpenseClaimDto> RemoveItemAsync(int employeeId, int claimId, int itemId, CancellationToken ct = default)
        {
            var claim = await LoadEditableAsync(employeeId, claimId, ct);

            var item = claim.Items.FirstOrDefault(i => i.Id == itemId)
                ?? throw new NotFoundException($"Item {itemId} was not found on claim {claimId}.");

            claim.Items.Remove(item);   // required relationship + cascade => deleted on save
            await RefreshAsync(claim, ct);
            await claims.SaveChangesAsync(ct);

            if (!string.IsNullOrEmpty(item.ReceiptPath))
            {
                try { await storage.DeleteAsync(item.ReceiptPath, ct); }
                catch { /* a leftover file is harmless; the item is already gone */ }
            }

            return claim.ToDto();
        }

        public async Task<ReceiptFileDto> GetReceiptAsync(
            int employeeId, bool canViewAll, int claimId, int itemId, CancellationToken ct = default)
        {
            var claim = await claims.GetByIdAsync(claimId, ct)
                ?? throw new NotFoundException($"Expense claim {claimId} was not found.");
            EnsureCanView(claim, employeeId, canViewAll);

            var item = claim.Items.FirstOrDefault(i => i.Id == itemId)
                ?? throw new NotFoundException($"Item {itemId} was not found on claim {claimId}.");
            if (string.IsNullOrEmpty(item.ReceiptPath))
                throw new NotFoundException("This item has no receipt.");

            var content = await storage.ReadAsync(item.ReceiptPath, ct)
                ?? throw new NotFoundException("The receipt file is missing from storage.");

            var extension = Path.GetExtension(item.ReceiptPath).ToLowerInvariant();
            return new ReceiptFileDto
            {
                Content = content,
                ContentType = ReceiptRules.ContentTypeFor(extension),
                FileName = $"{claim.ClaimNumber}-item{item.Id}{extension}"
            };
        }

        // ---------------------------- helpers -------------------------------- 

        private async Task<ExpenseClaim> LoadEditableAsync(int employeeId, int claimId, CancellationToken ct)
        {
            var claim = await claims.GetByIdAsync(claimId, ct)
                ?? throw new NotFoundException($"Expense claim {claimId} was not found.");

            if (claim.EmployeeId != employeeId)
                throw new ForbiddenException("You can only change your own expense claims.");
            if (claim.Status != ClaimStatus.Draft)
                throw new BusinessRuleException($"Only Draft claims can be changed. This claim is {claim.Status}.");

            return claim;
        }

        private static void EnsureCanView(ExpenseClaim claim, int employeeId, bool canViewAll)
        {
            if (canViewAll || claim.EmployeeId == employeeId) return;
            if (claim.ApprovalSteps.Any(s => s.ApproverId == employeeId || s.DelegatedToId == employeeId)) return;

            throw new ForbiddenException("You do not have access to this expense claim.");
        }

        private async Task<decimal> ResolveRateAsync(string currency, CancellationToken ct)
        {
            if (currency == Limits.BaseCurrency) return 1m;

            var rate = await rates.GetAsync(currency, ct)
                ?? throw new BusinessRuleException(
                    $"No exchange rate is configured for {currency}. Ask Finance to add one.");
            return rate.RateToBase;
        }

        // Recalculates policy flags and the claim total from the current items.
        private async Task RefreshAsync(ExpenseClaim claim, CancellationToken ct)
        {
            var employee = await employees.GetByIdAsync(claim.EmployeeId, ct)
                ?? throw new NotFoundException("Employee record not found.");
            var policy = await policyService.GetPolicyForAsync(employee, ct);

            policyService.FlagExpenseItems(claim.Items, policy);
            claim.TotalAmount = claim.Items.Sum(i => i.AmountInBase);
        }

        private static string ValidateReceipt(ReceiptUpload receipt)
        {
            if (receipt.Content.Length == 0)
                throw new BusinessRuleException("The receipt file is empty.");
            if (receipt.Content.Length > Limits.MaxReceiptBytes)
                throw new BusinessRuleException($"The receipt is larger than {Limits.MaxReceiptBytes / (1024 * 1024)} MB.");

            var extension = Path.GetExtension(receipt.FileName).ToLowerInvariant();
            if (!ReceiptRules.AllowedExtensions.Contains(extension))
                throw new BusinessRuleException("Receipts must be PDF, JPG or PNG files.");
            if (!ReceiptRules.MatchesSignature(extension, receipt.Content))
                throw new BusinessRuleException($"The file does not look like a real {extension} file.");

            return extension == ".jpeg" ? ".jpg" : extension;
        }
    }
}
