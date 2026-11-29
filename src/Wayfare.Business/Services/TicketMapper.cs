using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Services
{
    internal static class TicketMapper
    {
        public static TicketSummaryDto ToSummary(this SupportTicket t) => new()
        {
            Id = t.Id,
            TicketNumber = t.TicketNumber,
            Subject = t.Subject,
            Status = t.Status,
            RaisedById = t.RaisedById,
            RaisedByName = t.RaisedBy?.FullName,
            AssignedToId = t.AssignedToId,
            AssignedToName = t.AssignedTo?.FullName,
            TravelRequestId = t.TravelRequestId,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt
        };

        public static TicketDto ToDto(this SupportTicket t) => new()
        {
            Id = t.Id,
            TicketNumber = t.TicketNumber,
            Subject = t.Subject,
            Status = t.Status,
            RaisedById = t.RaisedById,
            RaisedByName = t.RaisedBy?.FullName,
            AssignedToId = t.AssignedToId,
            AssignedToName = t.AssignedTo?.FullName,
            TravelRequestId = t.TravelRequestId,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt,
            Description = t.Description,
            TravelRequestNumber = t.TravelRequest?.RequestNumber,
            Comments = t.Comments.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id).Select(c => new TicketCommentDto
            {
                Id = c.Id,
                AuthorId = c.AuthorId,
                AuthorName = c.Author?.FullName,
                Body = c.Body,
                CreatedAt = c.CreatedAt
            }).ToList()
        };
    }
}
