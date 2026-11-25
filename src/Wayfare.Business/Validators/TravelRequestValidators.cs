using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;
using Wayfare.Business.Dtos;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Validators
{
    // Shared rules; create and update differ only by RowVersion.
    public abstract class TravelRequestRules<T> : AbstractValidator<T> where T : TravelRequestSaveDto
    {
        protected TravelRequestRules()
        {
            RuleFor(x => x.Purpose).NotEmpty().MaximumLength(500);
            RuleFor(x => x.FromCity).NotEmpty().MaximumLength(100);
            RuleFor(x => x.ToCity).NotEmpty().MaximumLength(100);

            RuleFor(x => x.ToCity)
                .Must((x, to) => !string.Equals(x.FromCity?.Trim(), to?.Trim(), StringComparison.OrdinalIgnoreCase))
                .When(x => !string.IsNullOrWhiteSpace(x.FromCity) && !string.IsNullOrWhiteSpace(x.ToCity))
                .WithMessage("Destination must be different from the origin city.");

            RuleFor(x => x.StartDate).NotEmpty();
            RuleFor(x => x.EndDate).NotEmpty()
                .GreaterThanOrEqualTo(x => x.StartDate)
                .WithMessage("End date cannot be before the start date.");

            RuleFor(x => x.Currency).NotEmpty()
                .Matches("^[A-Z]{3}$")
                .WithMessage("Currency must be a 3-letter ISO code such as INR or USD.");

            RuleFor(x => x.AdvanceRequested).GreaterThanOrEqualTo(0);
        }
    }


    public class TravelRequestSaveValidator : TravelRequestRules<TravelRequestSaveDto> { }


    public class TravelRequestUpdateValidator : TravelRequestRules<TravelRequestUpdateDto>
    {
        public TravelRequestUpdateValidator()
        {
            RuleFor(x => x.RowVersion).NotEmpty().WithMessage("RowVersion is required to update a request.");
        }
    }


    public class ItinerarySegmentSaveValidator : AbstractValidator<ItinerarySegmentSaveDto>
    {
        public ItinerarySegmentSaveValidator()
        {
            RuleFor(x => x.Mode).IsInEnum();
            RuleFor(x => x.Origin).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Destination).NotEmpty().MaximumLength(100);
            RuleFor(x => x.DepartureAt).NotEmpty();
            RuleFor(x => x.ArrivalAt).NotEmpty()
                .GreaterThan(x => x.DepartureAt)
                .WithMessage("Arrival must be after departure.");
            RuleFor(x => x.EstimatedCost).GreaterThanOrEqualTo(0);

            When(x => x.Mode == TravelMode.Flight, () =>
            {
                RuleFor(x => x.TravelClass).NotNull().IsInEnum()
                    .WithMessage("Travel class is required for flights.");
            });

            When(x => x.Mode != TravelMode.Flight, () =>
            {
                RuleFor(x => x.TravelClass).Null()
                    .WithMessage("Travel class only applies to flights.");
            });

            When(x => x.Mode == TravelMode.Hotel, () =>
            {
                RuleFor(x => x.ArrivalAt)
                    .Must((x, checkOut) => checkOut.Date > x.DepartureAt.Date)
                    .WithMessage("Hotel check-out must be at least one day after check-in.");
            });
        }
    }
}
