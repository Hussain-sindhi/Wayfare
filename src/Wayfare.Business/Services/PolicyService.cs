using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Business.Services
{
    public class PolicyService(IPolicyRepository policies, TimeProvider time) : IPolicyService
    {
        public async Task<TravelPolicy> GetPolicyForAsync(Employee employee, CancellationToken ct = default)
        {
            var candidates = await policies.GetCandidatesAsync(employee.DepartmentId, employee.Grade, ct);

            return candidates.FirstOrDefault(p => p.DepartmentId == employee.DepartmentId)
                ?? candidates.FirstOrDefault(p => p.DepartmentId is null)
                ?? throw new BusinessRuleException(
                    $"No travel policy exists for grade {employee.Grade}. Ask an administrator to add one.");
        }

        public PolicyEvaluation EvaluateTravelRequest(TravelRequest request, TravelPolicy policy)
        {
            var violations = new List<string>();

            // 1. Booking lead time
            var today = time.GetUtcNow().UtcDateTime.Date;
            var leadDays = (request.StartDate.Date - today).Days;
            if (leadDays < policy.AdvanceBookingDays)
                violations.Add($"Booked {leadDays} day(s) before departure; policy requires at least {policy.AdvanceBookingDays}.");

            foreach (var s in request.Segments)
            {
                // 2. Flight class (enum order: Economy < PremiumEconomy < Business < First)
                if (s.Mode == TravelMode.Flight && s.TravelClass is { } flightClass && flightClass > policy.AllowedFlightClass)
                    violations.Add($"Flight {s.Origin} to {s.Destination}: {flightClass} exceeds the allowed class {policy.AllowedFlightClass}.");

                // 3. Hotel cost per night
                if (s.Mode == TravelMode.Hotel)
                {
                    var nights = Math.Max(1, (s.ArrivalAt.Date - s.DepartureAt.Date).Days);
                    var perNight = s.EstimatedCost / nights;
                    if (perNight > policy.MaxHotelPerNight)
                        violations.Add($"Hotel in {s.Destination}: {perNight:0.##} per night exceeds the limit of {policy.MaxHotelPerNight:0.##}.");
                }
            }

            return new PolicyEvaluation(violations);
        }

        public int FlagExpenseItems(IEnumerable<ExpenseItem> items, TravelPolicy policy)
        {
            var all = items.ToList();
            foreach (var item in all) item.IsPolicyViolation = false;

            // Lodging: each item is treated as one night.
            foreach (var item in all.Where(i => i.Category == ExpenseCategory.Lodging && i.AmountInBase > policy.MaxHotelPerNight))
                item.IsPolicyViolation = true;

            FlagDailyTotals(all, ExpenseCategory.Meals, policy.MaxMealPerDay);
            FlagDailyTotals(all, ExpenseCategory.LocalTransport, policy.MaxLocalTransportPerDay);

            return all.Count(i => i.IsPolicyViolation);
        }

        // If the day's total for a category is over the limit, every item in that group is flagged.
        private static void FlagDailyTotals(List<ExpenseItem> items, ExpenseCategory category, decimal limit)
        {
            foreach (var day in items.Where(i => i.Category == category).GroupBy(i => i.ExpenseDate.Date))
            {
                if (day.Sum(i => i.AmountInBase) <= limit) continue;
                foreach (var item in day) item.IsPolicyViolation = true;
            }
        }
    }
}
