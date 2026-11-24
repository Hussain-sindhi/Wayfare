using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Wayfare.Data.Entities
{
    public class ExpenseItem : AuditableEntity
    {
        public int ExpenseClaimId { get; set; }
        public ExpenseCategory Category { get; set; }
        public DateTime ExpenseDate { get; set; }
        public decimal Amount { get; set; }
        [MaxLength(3)] public string Currency { get; set; } = "INR";
        public decimal ExchangeRate { get; set; } = 1m;
        [MaxLength(150)] public string? Vendor { get; set; }
        [MaxLength(500)] public string? Description { get; set; }
        public bool IsPolicyViolation { get; set; }
        [MaxLength(500)] public string? ReceiptPath { get; set; }

        [NotMapped] public decimal AmountInBase => Math.Round(Amount * ExchangeRate, 2);

        public ExpenseClaim? ExpenseClaim { get; set; }
    }
}
