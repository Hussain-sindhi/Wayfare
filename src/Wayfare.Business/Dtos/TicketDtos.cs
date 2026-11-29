using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Constants;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Dtos
{
    // ---------- input ----------

    public class TicketCreateDto
    {
        public int? TravelRequestId { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class TicketCommentCreateDto
    {
        public string Body { get; set; } = string.Empty;
    }

    public class TicketAssignDto
    {
        public int AssigneeId { get; set; }
    }

    public class TicketStatusDto
    {
        public TicketStatus Status { get; set; }
    }

    public class TicketQuery
    {
        public TicketStatus? Status { get; set; }
        public bool UnassignedOnly { get; set; }
        public bool AssignedToMe { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = Limits.DefaultPageSize;
    }

    // ---------- output ----------

    public class TicketSummaryDto
    {
        public int Id { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public TicketStatus Status { get; set; }
        public int RaisedById { get; set; }
        public string? RaisedByName { get; set; }
        public int? AssignedToId { get; set; }
        public string? AssignedToName { get; set; }
        public int? TravelRequestId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class TicketCommentDto
    {
        public int Id { get; set; }
        public int AuthorId { get; set; }
        public string? AuthorName { get; set; }
        public string Body { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class TicketDto : TicketSummaryDto
    {
        public string Description { get; set; } = string.Empty;
        public string? TravelRequestNumber { get; set; }
        public List<TicketCommentDto> Comments { get; set; } = new();
    }

    public class AssigneeDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}
