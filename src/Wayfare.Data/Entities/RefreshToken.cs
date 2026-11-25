using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.Identity.Client;

namespace Wayfare.Data.Entities
{
    // Not an AuditableEntity: it is security plumbing, not business data.
    public class RefreshToken
    {
        public int Id { get; set; }
        [MaxLength(450)] public string IdentityUserId { get; set; } = string.Empty;
        [MaxLength(64)] public string TokenHash { get; set; } = string.Empty;   // SHA-256 hex

        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokedAt { get; set; }

        [NotMapped] public bool IsActive => RevokedAt is null && ExpiresAt > DateTime.UtcNow;
    }
}
