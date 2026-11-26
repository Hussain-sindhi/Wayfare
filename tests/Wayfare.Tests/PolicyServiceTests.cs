using System;
using System.Collections.Generic;
using System.Text;
using Moq;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Services;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class PolicyServiceTests
    {
        private static readonly DateTimeOffset Now = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

        private readonly Mock<IPolicyRepository> _repo = new();
        private readonly PolicyService _sut;

        public PolicyServiceTests() => _sut = new PolicyService(_repo.Object, new FixedTimeProvider(Now));

        private static Employee Emp() => new() { Id = 4, DepartmentId = 1, Grade = "G2" };

        private static TravelPolicy Policy(int? departmentId = null) => new()
        {
            DepartmentId = departmentId,
            Grade = "G2",
            MaxHotelPerNight = 4500,
            AllowedFlightClass = FlightClass.Economy,
            AdvanceBookingDays = 7,
            ManagerOnlyLimit = 35000,
            ExecutiveApprovalAbove = 125000
        };

        private static TravelRequest Request(DateTime start, params ItinerarySegment[] segments)
        {
            var r = new TravelRequest { StartDate = start, EndDate = start.AddDays(2) };
            foreach (var s in segments) r.Segments.Add(s);
            return r;
        }

        private static ItinerarySegment Flight(FlightClass cls) => new()
        {
            Mode = TravelMode.Flight,
            Origin = "AMD",
            Destination = "BOM",
            TravelClass = cls,
            EstimatedCost = 6000,
            DepartureAt = new DateTime(2026, 12, 20, 8, 0, 0),
            ArrivalAt = new DateTime(2026, 12, 20, 10, 0, 0)
        };

        private static ItinerarySegment Hotel(decimal cost, int nights) => new()
        {
            Mode = TravelMode.Hotel,
            Origin = "Mumbai",
            Destination = "Mumbai",
            EstimatedCost = cost,
            DepartureAt = new DateTime(2026, 12, 20, 14, 0, 0),
            ArrivalAt = new DateTime(2026, 12, 20, 11, 0, 0).AddDays(nights)
        };

        private static readonly DateTime FarStart = new(2026, 12, 20);

        // ---------- policy lookup ----------

        [Fact]
        public async Task GetPolicy_PrefersDepartmentSpecificOverCompanyWide()
        {
            var dept = Policy(departmentId: 1);
            var company = Policy();
            _repo.Setup(r => r.GetCandidatesAsync(1, "G2", It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new List<TravelPolicy> { company, dept });

            var result = await _sut.GetPolicyForAsync(Emp(), default);

            Assert.Same(dept, result);
        }

        [Fact]
        public async Task GetPolicy_FallsBackToCompanyWide()
        {
            var company = Policy();
            _repo.Setup(r => r.GetCandidatesAsync(1, "G2", It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new List<TravelPolicy> { company });

            Assert.Same(company, await _sut.GetPolicyForAsync(Emp(), default));
        }

        [Fact]
        public async Task GetPolicy_NoneExists_Throws()
        {
            _repo.Setup(r => r.GetCandidatesAsync(1, "G2", It.IsAny<CancellationToken>()))
                 .ReturnsAsync(new List<TravelPolicy>());

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.GetPolicyForAsync(Emp(), default));
        }

        // ---------- evaluation ----------

        [Fact]
        public void Evaluate_EnoughNoticeAndWithinLimits_NoViolation()
        {
            var result = _sut.Evaluate(Request(FarStart, Flight(FlightClass.Economy), Hotel(8000, 2)));

            Assert.False(result.HasViolation);
            Assert.Null(result.Notes);
        }

        [Fact]
        public void Evaluate_ShortNotice_IsFlagged()
        {
            var result = _sut.Evaluate(Request(new DateTime(2026, 11, 28), Flight(FlightClass.Economy)));

            Assert.True(result.HasViolation);
            Assert.Contains("2 day(s)", result.Notes);
        }

        [Fact]
        public void Evaluate_FlightAboveAllowedClass_IsFlagged()
        {
            var result = _sut.Evaluate(Request(FarStart, Flight(FlightClass.Business)));

            Assert.True(result.HasViolation);
        }

        [Fact]
        public void Evaluate_FlightAtAllowedClass_IsNotFlagged()
        {
            Assert.False(_sut.Evaluate(Request(FarStart, Flight(FlightClass.Economy))).HasViolation);
        }

        [Fact]
        public void Evaluate_HotelAboveNightlyLimit_IsFlagged()
        {
            // 12000 over 2 nights = 6000 per night > 4500
            var result = _sut.Evaluate(Request(FarStart, Hotel(12000, 2)));

            Assert.True(result.HasViolation);
        }

        [Fact]
        public void Evaluate_HotelWithinNightlyLimit_IsNotFlagged()
        {
            // 8000 over 2 nights = 4000 per night
            Assert.False(_sut.Evaluate(Request(FarStart, Hotel(8000, 2))).HasViolation);
        }

        [Fact]
        public void Evaluate_MultipleProblems_AreAllReported()
        {
            var result = _sut.Evaluate(Request(new DateTime(2026, 11, 28), Flight(FlightClass.First), Hotel(12000, 2)));

            Assert.Equal(3, result.Violations.Count);
        }
    }

    internal static class PolicyServiceTestExtensions
    {
        private static TravelPolicy DefaultPolicy() => new()
        {
            Grade = "G2",
            MaxHotelPerNight = 4500,
            AllowedFlightClass = FlightClass.Economy,
            AdvanceBookingDays = 7
        };

        public static Wayfare.Business.Interfaces.PolicyEvaluation Evaluate(this PolicyService sut, TravelRequest request) =>
            sut.EvaluateTravelRequest(request, DefaultPolicy());
    }
}
