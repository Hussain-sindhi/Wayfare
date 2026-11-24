using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;    

namespace Wayfare.Data.Entities
{
    public class TravelRequest : AuditableEntity
    {
        [MaxLength(30)] public string RequestNumber { get; set; } = string.Empty;      // TR-2026-000123 (e.g.)
        public int EmployeeId { get; set; }
        [MaxLength(500)] public string Purpose { get; set; } = string.Empty;
        [MaxLength(100)] public string FromCity { get; set; } = string.Empty;
        [MaxLength(100)] public string ToCity { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal EstimatedCost { get; set; }
        [MaxLength(3)] public string Currency { get; set; } = "INR";
        public decimal AdvanceRequested { get; set; }
        public RequestStatus Status { get; set; } = RequestStatus.Draft;
        public bool HasPolicyViolation { get; set; }
        [MaxLength(2000)] public string? PolicyViolationDetails { get; set; } = string.Empty;


        public Employee? Employee { get; set; }
        public ICollection<ItinerarySegment> Segments { get; set; } = new List<ItinerarySegment>();
        public ICollection<ApprovalStep> ApprovalSteps { get; set; } = new List<ApprovalStep>();
        public ICollection<ExpenseClaim> ExpenseClaims { get; set; } = new List<ExpenseClaim>();
    }
}
