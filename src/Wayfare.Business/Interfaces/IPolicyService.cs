
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;

namespace Wayfare.Business.Interfaces
{
    public record PolicyEvaluation(IReadOnlyList<string> Violations)
    {
        public bool HasViolation => Violations.Count > 0;
        public string? Notes => HasViolation ? string.Join(" | ", Violations) : null;
    }

    public interface IPolicyService
    {
        // Department + grade policy, else company-wide for the grade, else BusinessRuleException.
        Task<TravelPolicy> GetPolicyForAsync(Employee employee, CancellationToken ct = default);

        // Pure rule check, no database. Needs request.Segments loaded.
        PolicyEvaluation EvaluateTravelRequest(TravelRequest request, TravelPolicy policy);

        // Sets IsPolicyViolation on every item (clearing stale flags first) and returns how many are flagged.
        // Uses AmountInBase, so foreign-currency items are compared in INR.
        int FlagExpenseItems(IEnumerable<ExpenseItem> items, TravelPolicy policy);
    }
}
