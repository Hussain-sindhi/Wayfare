using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Entities
{
    public class ExpenseClaim : AuditableEntity 
    {
        [MaxLength(30)] public string ClaimNumber { get; set; } = string.Empty;
        public int TravelRequestId { get; set; }
        public int EmployeeId { get; set; }
        public ClaimStatus Status { get; set; } = ClaimStatus.Draft;
        public decimal TotalAmount { get; set; }
        public decimal AdvanceAdjusted { get; set; }   // // amount to be adjusted against the advanced travel allowance
        [MaxLength(100)] public string? PaymentReference { get; set; }
        public DateTime? PaidAt { get; set; }

        [NotMapped] public decimal NetPayable => TotalAmount - AdvanceAdjusted;

        public TravelRequest? TravelRequest { get; set; }
        public Employee? Employee { get; set; }
        public ICollection<ExpenseItem> Items { get; set; } = new List<ExpenseItem>();
        public ICollection<ApprovalStep> ApprovalSteps { get; set; } = new List<ApprovalStep>();
    }
}
