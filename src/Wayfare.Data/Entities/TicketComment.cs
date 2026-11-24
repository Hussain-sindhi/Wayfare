using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;

namespace Wayfare.Data.Entities
{
    public class TicketComment : AuditableEntity
    {
        public int SupportTicketId { get; set; }
        public int AuthorId { get; set; }
        [MaxLength(4000)] public string Body { get; set; } = string.Empty;

        public SupportTicket? SupportTicket { get; set; }
        public Employee? Author { get; set; }
    }
}
