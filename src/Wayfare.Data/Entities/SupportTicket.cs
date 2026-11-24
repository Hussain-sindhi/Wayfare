using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;

namespace Wayfare.Data.Entities
{
    public class SupportTicket : AuditableEntity
    {
        [MaxLength(30)] public string TicketNumber { get; set; } = string.Empty;
        public int RaisedById { get; set; }
        public int? AssignedToId { get; set; }
        public int? TravelRequestId { get; set; }
        [MaxLength(200)] public string Subject { get; set; } = string.Empty;
        [MaxLength(4000)] public string Description { get; set; } = string.Empty;
        public TicketStatus Status { get; set; } = TicketStatus.Open;

        public Employee? RaisedBy { get; set; }
        public Employee? AssignedTo { get; set; }
        public TravelRequest? TravelRequest { get; set; }
        public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
    }
}
