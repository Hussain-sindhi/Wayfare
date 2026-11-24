using System;
using System.Collections.Generic;
using System.Text;

namespace Wayfare.Data.Entities
{
    public enum ApproverRole
    {
        Manager = 1,
        DepartmentHead = 2,
        Finance = 3,
        Executive = 4
    }

    public enum RequestStatus
    {
        Draft = 1,
        Submitted = 2,
        InApproval = 3,
        Approved = 4,
        Rejected = 5,
        Cancelled = 6,
        ItineraryRecorded = 7,         // set by the travel desk; no external booking API yet
        Completed = 8
    }

    public enum ApprovalDecision
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2,
        Skipped = 3
    }

    public enum ClaimStatus
    {
        Draft = 1,
        Submitted = 2,
        InApproval = 3,
        FinanceReview = 4,
        Approved = 5,
        Rejected = 6,
        Paid = 7
    }

    public enum TravelMode
    {
        Flight = 1,
        Hotel = 2,
        Cab = 3,
        Train = 4,
        Bus = 5,
        Other = 6
    }


    // Ordered lowest to highest so numeric comparison works (Economy < PremiumEconomy < Business < First)
    public enum FlightClass
    {
        Economy = 1,
        PremiumEconomy = 2,
        Business = 3,
        First = 4
    }

    public enum ExpenseCategory
    {
        Airfare = 1,
        Lodging = 2,
        Meals = 3,
        LocalTransport = 4,
        Visa = 5,
        Miscellaneous = 6
    }

    public enum TicketStatus
    {
        Open = 1,
        InProgress = 2,
        Resolved = 3,
        Closed = 4
    }
}