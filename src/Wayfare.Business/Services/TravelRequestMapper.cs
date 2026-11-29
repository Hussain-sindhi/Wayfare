using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Services
{
    internal static class TravelRequestMapper
    {
        public static TravelRequestDto ToDto(this TravelRequest r) => new()
        {
            Id = r.Id,
            RequestNumber = r.RequestNumber,
            EmployeeId = r.EmployeeId,
            EmployeeName = r.Employee?.FullName,
            Purpose = r.Purpose,
            FromCity = r.FromCity,
            ToCity = r.ToCity,
            StartDate = r.StartDate,
            EndDate = r.EndDate,
            EstimatedCost = r.EstimatedCost,
            Currency = r.Currency,
            AdvanceRequested = r.AdvanceRequested,
            Status = r.Status,
            HasPolicyViolation = r.HasPolicyViolation,
            ViolationNotes = r.ViolationNotes,
            RowVersion = Convert.ToBase64String(r.RowVersion),
            CreatedAt = r.CreatedAt,
            Segments = r.Segments.OrderBy(s => s.DepartureAt).Select(s => s.ToDto()).ToList(),
            Approvals = r.ApprovalSteps.OrderBy(a => a.Sequence).Select(a => a.ToDto()).ToList()
        };

        public static ItinerarySegmentDto ToDto(this ItinerarySegment s) => new()
        {
            Id = s.Id,
            Mode = s.Mode,
            Origin = s.Origin,
            Destination = s.Destination,
            DepartureAt = s.DepartureAt,
            ArrivalAt = s.ArrivalAt,
            TravelClass = s.TravelClass,
            EstimatedCost = s.EstimatedCost,
            BookingReference = s.BookingReference
        };

        public static ApprovalStepDto ToDto(this ApprovalStep a) => new()
        {
            Id = a.Id,
            Sequence = a.Sequence,
            Role = a.Role,
            ApproverId = a.ApproverId,
            ApproverName = a.Approver?.FullName,
            DelegatedToId = a.DelegatedToId,
            Decision = a.Decision,
            Comments = a.Comments,
            DecidedAt = a.DecidedAt,
            DueAt = a.DueAt
        };
    }
}