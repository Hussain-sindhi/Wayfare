using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Validators
{
    public class ApprovalDecideValidator : AbstractValidator<ApprovalDecideDto>
    {
        public ApprovalDecideValidator()
        {
            RuleFor(x => x.Decision)
                .Must(d => d is ApprovalDecision.Approved or ApprovalDecision.Rejected)
                .WithMessage("Decision must be Approved or Rejected.");

            RuleFor(x => x.Comments)
                .NotEmpty().When(x => x.Decision == ApprovalDecision.Rejected)
                .WithMessage("Comments are required when rejecting a request.");

            RuleFor(x => x.Comments).MaximumLength(1000);
        }
    }
}
