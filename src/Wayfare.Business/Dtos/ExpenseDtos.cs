using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Constants;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Dtos
{
    public class ExpenseDtos
    {
        // ---------- input ----------

        public class ExpenseClaimCreateDto
        {
            public int TravelRequestId { get; set; }
        }

        public class ExpenseItemSaveDto
        {
            public ExpenseCategory Category { get; set; }
            public DateTime ExpenseDate { get; set; }
            public decimal Amount { get; set; }
            public string Currency { get; set; } = Limits.BaseCurrency;   // the exchange rate is looked up, never sent
            public string? Vendor { get; set; }
            public string? Description { get; set; }
        }

        // The controller turns an uploaded file into this so Business needs no web types.
        public record ReceiptUpload(byte[] Content, string FileName);

        public class PayClaimDto
        {
            public string PaymentReference { get; set; } = string.Empty;
        }

        public class ExpenseClaimQuery
        {
            public ClaimStatus? Status { get; set; }
            public int Page { get; set; } = 1;
            public int PageSize { get; set; } = Limits.DefaultPageSize;
        }

        public class ExchangeRateSetDto
        {
            public decimal RateToBase { get; set; }
        }

        // ---------- output ----------

        public class ExpenseItemDto
        {
            public int Id { get; set; }
            public ExpenseCategory Category { get; set; }
            public DateTime ExpenseDate { get; set; }
            public decimal Amount { get; set; }
            public string Currency { get; set; } = string.Empty;
            public decimal ExchangeRate { get; set; }
            public decimal AmountInBase { get; set; }
            public string? Vendor { get; set; }
            public string? Description { get; set; }
            public bool IsPolicyViolation { get; set; }
            public bool HasReceipt { get; set; }
        }

        public class ExpenseClaimDto
        {
            public int Id { get; set; }
            public string ClaimNumber { get; set; } = string.Empty;
            public int TravelRequestId { get; set; }
            public string? TravelRequestNumber { get; set; }
            public int EmployeeId { get; set; }
            public string? EmployeeName { get; set; }
            public ClaimStatus Status { get; set; }
            public decimal TotalAmount { get; set; }
            public decimal AdvanceAdjusted { get; set; }
            public decimal NetPayable { get; set; }
            public string? PaymentReference { get; set; }
            public DateTime? PaidAt { get; set; }
            public bool HasPolicyViolation { get; set; }
            public string RowVersion { get; set; } = string.Empty;
            public DateTime CreatedAt { get; set; }
            public List<ExpenseItemDto> Items { get; set; } = new();
            public List<ApprovalStepDto> Approvals { get; set; } = new();
        }

        public class ClaimDecisionResultDto
        {
            public int StepId { get; set; }
            public ApprovalDecision Decision { get; set; }
            public int ClaimId { get; set; }
            public string ClaimNumber { get; set; } = string.Empty;
            public ClaimStatus ClaimStatus { get; set; }
        }

        public class PendingClaimApprovalDto
        {
            public int StepId { get; set; }
            public int Sequence { get; set; }
            public ApproverRole Role { get; set; }
            public DateTime? DueAt { get; set; }
            public bool ActingAsDelegate { get; set; }
            public string EmployeeName { get; set; } = string.Empty;
            public ExpenseClaimDto Claim { get; set; } = new();
        }

        public class ReceiptFileDto
        {
            public byte[] Content { get; set; } = Array.Empty<byte>();
            public string ContentType { get; set; } = string.Empty;
            public string FileName { get; set; } = string.Empty;
        }

        public class ExchangeRateDto
        {
            public string Currency { get; set; } = string.Empty;
            public decimal RateToBase { get; set; }
            public DateTime UpdatedAt { get; set; }
        }
    }
}