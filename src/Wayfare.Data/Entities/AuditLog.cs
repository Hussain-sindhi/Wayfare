using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.Eventing.Reader;

namespace Wayfare.Data.Entities
{
    public class AuditLog 
    {
        public long Id { get; set; }
        [MaxLength(100)] public string EntityName { get; set; } = string.Empty;
        public int EntityId { get; set; }
        [MaxLength(20)] public string Action { get; set; } = string.Empty;   // Added, Modified, Deleted
        public string? OldValues { get; set; }
        public string? NewValues { get; set; }
        [MaxLength(450)] public string? UserId { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
