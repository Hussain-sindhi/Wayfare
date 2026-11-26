using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Data.Entities
{
    public class ItinerarySegment : AuditableEntity
    {
        public int TravelRequestId { get; set; }
        public TravelMode Mode { get; set; }
        [MaxLength(100)] public string Origin { get; set; } = string.Empty;
        [MaxLength(100)] public string Destination { get; set; } = string.Empty;
        public DateTime DepartureAt { get; set; }
        public DateTime ArrivalAt { get; set; }
        public FlightClass? TravelClass { get; set; }  // only applicable for flights
        public decimal EstimatedCost { get; set; }
        [MaxLength(100)] public string? BookingReference { get; set; }

        public TravelRequest? TravelRequest { get; set; }
    }
}