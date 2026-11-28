using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Api.Extensions;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Api.Controllers
{
    // Multipart form: the receipt file travels together with the item fields.
    public class ExpenseItemForm
    {
        public ExpenseCategory Category { get; set; }
        public DateTime ExpenseDate { get; set; }
        public decimal Amount { get; set; }
        public string? Currency { get; set; }
        public string? Vendor { get; set; }
        public string? Description { get; set; }
        public IFormFile? Receipt { get; set; }
    }

    [ApiController]
    [Route("api/claims")]
    [Authorize]
    public class ExpenseClaimsController(IExpenseClaimService claimsService, IClaimWorkflowService workflow) : ControllerBase
    {
        private bool CanViewAll => User.IsInRole(Roles.Finance) || User.IsInRole(Roles.Admin);

        [HttpPost]
        public async Task<ActionResult<ExpenseClaimDto>> Create(ExpenseClaimCreateDto dto, CancellationToken ct)
        {
            var created = await claimsService.CreateAsync(User.GetEmployeeId(), dto, ct);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        [HttpGet("mine")]
        public async Task<ActionResult<PagedResult<ExpenseClaimDto>>> Mine([FromQuery] ExpenseClaimQuery query, CancellationToken ct) =>
            Ok(await claimsService.GetMineAsync(User.GetEmployeeId(), query, ct));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ExpenseClaimDto>> Get(int id, CancellationToken ct) =>
            Ok(await claimsService.GetAsync(User.GetEmployeeId(), CanViewAll, id, ct));

        [HttpPost("{id:int}/items")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(Limits.MaxReceiptBytes + 1_000_000)]
        public async Task<ActionResult<ExpenseClaimDto>> AddItem(int id, [FromForm] ExpenseItemForm form, CancellationToken ct)
        {
            ReceiptUpload? receipt = null;
            if (form.Receipt is { Length: > 0 } file)
            {
                if (file.Length > Limits.MaxReceiptBytes)
                    throw new BusinessRuleException($"The receipt is larger than {Limits.MaxReceiptBytes / (1024 * 1024)} MB.");

                using var buffer = new MemoryStream();
                await file.CopyToAsync(buffer, ct);
                receipt = new ReceiptUpload(buffer.ToArray(), file.FileName);
            }

            var dto = new ExpenseItemSaveDto
            {
                Category = form.Category,
                ExpenseDate = form.ExpenseDate,
                Amount = form.Amount,
                Currency = string.IsNullOrWhiteSpace(form.Currency) ? Limits.BaseCurrency : form.Currency.Trim().ToUpperInvariant(),
                Vendor = form.Vendor,
                Description = form.Description
            };

            return Ok(await claimsService.AddItemAsync(User.GetEmployeeId(), id, dto, receipt, ct));
        }

        [HttpDelete("{id:int}/items/{itemId:int}")]
        public async Task<ActionResult<ExpenseClaimDto>> RemoveItem(int id, int itemId, CancellationToken ct) =>
            Ok(await claimsService.RemoveItemAsync(User.GetEmployeeId(), id, itemId, ct));

        [HttpGet("{id:int}/items/{itemId:int}/receipt")]
        public async Task<IActionResult> Receipt(int id, int itemId, CancellationToken ct)
        {
            var file = await claimsService.GetReceiptAsync(User.GetEmployeeId(), CanViewAll, id, itemId, ct);
            return File(file.Content, file.ContentType, file.FileName);
        }

        [HttpPost("{id:int}/submit")]
        public async Task<ActionResult<ExpenseClaimDto>> Submit(int id, CancellationToken ct) =>
            Ok(await workflow.SubmitAsync(User.GetEmployeeId(), id, ct));

        // ---- manager / department head ----

        [HttpGet("pending-approvals")]
        public async Task<ActionResult<List<PendingClaimApprovalDto>>> Pending(CancellationToken ct) =>
            Ok(await workflow.GetPendingAsync(User.GetEmployeeId(), ct));

        [HttpPost("approvals/{stepId:int}/decide")]
        public async Task<ActionResult<ClaimDecisionResultDto>> Decide(int stepId, ApprovalDecideDto dto, CancellationToken ct) =>
            Ok(await workflow.DecideStepAsync(User.GetEmployeeId(), stepId, dto, ct));

        // ---- finance ----

        [HttpGet("finance-queue")]
        [Authorize(Roles = Roles.Finance)]
        public async Task<ActionResult<PagedResult<ExpenseClaimDto>>> FinanceQueue([FromQuery] ExpenseClaimQuery query, CancellationToken ct) =>
            Ok(await workflow.GetFinanceQueueAsync(query, ct));

        [HttpPost("{id:int}/finance-decision")]
        [Authorize(Roles = Roles.Finance)]
        public async Task<ActionResult<ExpenseClaimDto>> FinanceDecision(int id, ApprovalDecideDto dto, CancellationToken ct) =>
            Ok(await workflow.FinanceDecideAsync(User.GetEmployeeId(), id, dto, ct));

        [HttpPost("{id:int}/pay")]
        [Authorize(Roles = Roles.Finance)]
        public async Task<ActionResult<ExpenseClaimDto>> Pay(int id, PayClaimDto dto, CancellationToken ct) =>
            Ok(await workflow.PayAsync(User.GetEmployeeId(), id, dto, ct));

    }
}
