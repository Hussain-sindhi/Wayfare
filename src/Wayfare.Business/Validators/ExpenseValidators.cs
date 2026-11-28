using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Business.Validators
{
    public class ExpenseItemSaveValidator : AbstractValidator<ExpenseItemSaveDto>
    {
        public ExpenseItemSaveValidator()
        {
            RuleFor(x => x.Category).IsInEnum();
            RuleFor(x => x.ExpenseDate).NotEmpty();

            RuleFor(x => x.Amount)
                .GreaterThan(0)
                .LessThan(10_000_000m)
                .Must(a => decimal.Round(a, 2) == a).WithMessage("Amount can have at most 2 decimal places.");

            RuleFor(x => x.Currency).NotEmpty()
                .Matches("^[A-Z]{3}$").WithMessage("Currency must be a 3-letter ISO code such as INR or USD.");

            RuleFor(x => x.Vendor).MaximumLength(150);
            RuleFor(x => x.Description).MaximumLength(500);
        }
    }

    public class PayClaimValidator : AbstractValidator<PayClaimDto>
    {
        public PayClaimValidator()
        {
            RuleFor(x => x.PaymentReference).NotEmpty().MaximumLength(100);
        }
    }

    public class ExchangeRateSetValidator : AbstractValidator<ExchangeRateSetDto>
    {
        public ExchangeRateSetValidator()
        {
            RuleFor(x => x.RateToBase).GreaterThan(0).LessThan(1_000_000m);
        }
    }
}
