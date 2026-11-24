using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;

namespace Wayfare.Data.Entities
{
    public class ApprovalStep : AuditableEntity
    {
        public int? TravelRequestId { get; set; }
        public int? ExpenseClaimId { get; set; }
        public int Sequence { get; set; }
        public ApproverRole Role { get; set; }
        public int ApproverId { get; set; }
        public int? DelegatedToId { get; set; }
        public ApprovalDecision? Decision { get; set; } = ApprovalDecision.Pending;
        [MaxLength(1000)] public string? Comments { get; set; }
        public DateTime? DecidedAt { get; set; }
        public DateTime? DueAt { get; set; }

        public TravelRequest? TravelRequest { get; set; }
        public ExpenseClaim? ExpenseClaim { get; set; }
        public Employee? Approver { get; set; }
        public Employee? DelegatedTo { get; set; }
    }
}
