    using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;    

namespace Wayfare.Data.Entities
{
    public class TravelPolicy : AuditableEntity
    {
        public int? DepartmentId { get; set; }         // null = company-wide policy
        [MaxLength(20)] public string Grade { get; set; } = string.Empty;
        public decimal MaxHotelPerNight { get; set; }
        public decimal MaxMealPerDay { get; set; }
        public decimal MaxLocalTransportPerDay { get; set; }
        public FlightClass AllowedFlightClass { get; set; }
        public int AdvancedBookingDays { get; set; }
        public decimal ManagerOnlyLimit { get; set; }  
        public decimal ExecutiveApprovalAbove { get; set; }

        public Department? Department { get; set; }

    }
}
