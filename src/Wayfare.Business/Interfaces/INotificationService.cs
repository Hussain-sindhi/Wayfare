using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Interfaces
{
    public interface INotificationService
    {
        // An approver has a step they can act on now.
        Task ApprovalRequestedAsync(Employee approver, TravelRequest request, ApprovalStep step, CancellationToken ct = default);

        // The request reached a final state (Approved or Rejected).
        Task RequestDecidedAsync(Employee requester, TravelRequest request, string? comments, CancellationToken ct = default);

        // A step was reassigned because it was overdue.
        Task StepEscalatedAsync(Employee newApprover, Employee originalApprover, TravelRequest request, CancellationToken ct = default);

        // Generic expense-claim message (approval needed, rejected, approved, paid ...).
        Task ClaimEventAsync(Employee recipient, ExpenseClaim claim, string message, CancellationToken ct = default);

        // Generic travel-request message (itinerary recorded, and so on).
        Task RequestEventAsync(Employee recipient, TravelRequest request, string message, CancellationToken ct = default);
    }
}
