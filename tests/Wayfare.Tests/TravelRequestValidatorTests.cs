using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;
using Wayfare.Business.Validators;
using Wayfare.Data.Entities;

namespace Wayfare.Tests
{
    public class TravelRequestValidatorTests
    {
        private static TravelRequestSaveDto ValidRequest() => new()
        {
            Purpose = "Client workshop",
            FromCity = "Ahmedabad",
            ToCity = "Mumbai",
            StartDate = new DateTime(2026, 12, 10),
            EndDate = new DateTime(2026, 12, 12),
            Currency = "INR",
            AdvanceRequested = 0
        };

        private static ItinerarySegmentSaveDto ValidFlight() => new()
        {
            Mode = TravelMode.Flight,
            Origin = "Ahmedabad",
            Destination = "Mumbai",
            DepartureAt = new DateTime(2026, 12, 10, 8, 0, 0),
            ArrivalAt = new DateTime(2026, 12, 10, 9, 30, 0),
            TravelClass = FlightClass.Economy,
            EstimatedCost = 6500
        };


        [Fact]
        public void Request_Valid_Passes() =>
        Assert.True(new TravelRequestSaveValidator().Validate(ValidRequest()).IsValid);

        [Fact]
        public void Request_EndBeforeStart_Fails()
        {
            var dto = ValidRequest();
            dto.EndDate = dto.StartDate.AddDays(-1);

            var result = new TravelRequestSaveValidator().Validate(dto);

            Assert.Contains(result.Errors, e => e.PropertyName == nameof(dto.EndDate));
        }

        [Fact]
        public void Request_SameOriginAndDestination_Fails()
        {
            var dto = ValidRequest();
            dto.ToCity = "ahmedabad";

            Assert.False(new TravelRequestSaveValidator().Validate(dto).IsValid);
        }

        [Fact]
        public void Request_BadCurrency_Fails()
        {
            var dto = ValidRequest();
            dto.Currency = "rupees";

            Assert.False(new TravelRequestSaveValidator().Validate(dto).IsValid);
        }

        [Fact]
        public void Segment_FlightWithoutClass_Fails()
        {
            var dto = ValidFlight();
            dto.TravelClass = null;

            Assert.False(new ItinerarySegmentSaveValidator().Validate(dto).IsValid);
        }

        [Fact]
        public void Segment_HotelSameDayCheckout_Fails()
        {
            var dto = ValidFlight();
            dto.Mode = TravelMode.Hotel;
            dto.TravelClass = null;
            dto.DepartureAt = new DateTime(2026, 12, 10, 14, 0, 0);
            dto.ArrivalAt = new DateTime(2026, 12, 10, 18, 0, 0);

            Assert.False(new ItinerarySegmentSaveValidator().Validate(dto).IsValid);
        }

    }
}
