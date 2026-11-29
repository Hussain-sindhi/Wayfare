using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Services
{
    // Stand-in until real email is wired up. It only writes what WOULD be sent to the log.
    public class LoggingNotificationService(ILogger<LoggingNotificationService> logger) : INotificationService
    {
        public Task ApprovalRequestedAsync(Employee approver, TravelRequest request, ApprovalStep step, CancellationToken ct = default)
        {
            logger.LogInformation(
                "EMAIL to {To}: {Number} needs your approval (tier {Tier}, due {Due:u}). Purpose: {Purpose}",
                approver.Email, request.RequestNumber, step.Sequence, step.DueAt, request.Purpose);
            return Task.CompletedTask;
        }

        public Task RequestDecidedAsync(Employee requester, TravelRequest request, string? comments, CancellationToken ct = default)
        {
            logger.LogInformation(
                "EMAIL to {To}: your request {Number} is now {Status}. {Comments}",
                requester.Email, request.RequestNumber, request.Status, comments);
            return Task.CompletedTask;
        }

        public Task StepEscalatedAsync(Employee newApprover, Employee originalApprover, TravelRequest request, CancellationToken ct = default)
        {
            logger.LogInformation(
                "EMAIL to {To}: {Number} was escalated to you because {Original} did not respond in time.",
                newApprover.Email, request.RequestNumber, originalApprover.FullName);
            return Task.CompletedTask;
        }

        public Task ClaimEventAsync(Employee recipient, ExpenseClaim claim, string message, CancellationToken ct = default)
        {
            logger.LogInformation("EMAIL to {To}: claim {Number}: {Message}", recipient.Email, claim.ClaimNumber, message);
            return Task.CompletedTask;
        }

        public Task RequestEventAsync(Employee recipient, TravelRequest request, string message, CancellationToken ct = default)
        {
            logger.LogInformation("EMAIL to {To}: request {Number}: {Message}", recipient.Email, request.RequestNumber, message);
            return Task.CompletedTask;
        }
    }
}
