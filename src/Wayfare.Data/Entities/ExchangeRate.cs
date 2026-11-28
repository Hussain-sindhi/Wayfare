using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;

namespace Wayfare.Data.Entities
{
    public class ExchangeRate : AuditableEntity
    {
        [MaxLength(3)] public string Currency { get; set; } = string.Empty;   // e.g. USD
        public decimal RateToBase { get; set; }                               // 1 unit of Currency = RateToBase INR
    }
}
