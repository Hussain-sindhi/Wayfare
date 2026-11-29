using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Constants;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Dtos
{
    // ---------- input ----------
    public class TravelRequestSaveDto
    {
        public string Purpose { get; set; } = string.Empty;
        public string FromCity { get; set; } = string.Empty;
        public string ToCity { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Currency { get; set; } = "INR";
        public decimal AdvanceRequested { get; set; }
    }


    public class TravelRequestUpdateDto : TravelRequestSaveDto
    {
        // The value the client got from the last response. Stale value => HTTP 409.
        public string RowVersion { get; set; } = string.Empty;
    }


    public class ItinerarySegmentSaveDto
    {
        public TravelMode Mode { get; set; }
        public string Origin { get; set; } = string.Empty;
        public string Destination { get; set; } = string.Empty;
        public DateTime DepartureAt { get; set; }     // Hotel: check-in
        public DateTime ArrivalAt { get; set; }       // Hotel: check-out
        public FlightClass? TravelClass { get; set; } // Flights only
        public decimal EstimatedCost { get; set; }
    }


    public class TravelRequestQuery
    {
        public RequestStatus? Status { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = Limits.DefaultPageSize;
    }


    // ---------- output ----------
    public class ItinerarySegmentDto
    {
        public int Id { get; set; }
        public TravelMode Mode { get; set; }
        public string Origin { get; set; } = string.Empty;
        public string Destination { get; set; } = string.Empty;
        public DateTime DepartureAt { get; set; }
        public DateTime ArrivalAt { get; set; }
        public FlightClass? TravelClass { get; set; }
        public decimal EstimatedCost { get; set; }
        public string? BookingReference { get; set; }
    }


    public class TravelRequestDto
    {
        public int Id { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public int EmployeeId { get; set; }
        public string? EmployeeName { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public string FromCity { get; set; } = string.Empty;
        public string ToCity { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal EstimatedCost { get; set; }
        public string Currency { get; set; } = string.Empty;
        public decimal AdvanceRequested { get; set; }
        public RequestStatus Status { get; set; }
        public bool HasPolicyViolation { get; set; }
        public string? ViolationNotes { get; set; }
        public string RowVersion { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public List<ItinerarySegmentDto> Segments { get; set; } = new();
        public List<ApprovalStepDto> Approvals { get; set; } = new();
    }



}
