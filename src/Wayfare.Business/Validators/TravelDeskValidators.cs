using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;

namespace Wayfare.Business.Validators
{
    public class BookingRecordValidator : AbstractValidator<BookingRecordDto>
    {
        public BookingRecordValidator()
        {
            RuleFor(x => x.BookingReference).NotEmpty().MaximumLength(50);
        }
    }
}