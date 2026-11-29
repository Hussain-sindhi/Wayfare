using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;

namespace Wayfare.Business.Validators
{
    public class TicketCreateValidator : AbstractValidator<TicketCreateDto>
    {
        public TicketCreateValidator()
        {
            RuleFor(x => x.Subject).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
            RuleFor(x => x.TravelRequestId).GreaterThan(0).When(x => x.TravelRequestId.HasValue);
        }
    }

    public class TicketCommentValidator : AbstractValidator<TicketCommentCreateDto>
    {
        public TicketCommentValidator()
        {
            RuleFor(x => x.Body).NotEmpty().MaximumLength(4000);
        }
    }

    public class TicketAssignValidator : AbstractValidator<TicketAssignDto>
    {
        public TicketAssignValidator()
        {
            RuleFor(x => x.AssigneeId).GreaterThan(0);
        }
    }

    public class TicketStatusValidator : AbstractValidator<TicketStatusDto>
    {
        public TicketStatusValidator()
        {
            RuleFor(x => x.Status).IsInEnum();
        }
    }
}
