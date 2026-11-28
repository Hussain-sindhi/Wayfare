using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Data.Entities;
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Business.Services
{
    internal static class ExpenseClaimMapper
    {
        public static ExpenseClaimDto ToDto(this ExpenseClaim c) => new()
        {
            Id = c.Id,
            ClaimNumber = c.ClaimNumber,
            TravelRequestId = c.TravelRequestId,
            TravelRequestNumber = c.TravelRequest?.RequestNumber,
            EmployeeId = c.EmployeeId,
            EmployeeName = c.Employee?.FullName,
            Status = c.Status,
            TotalAmount = c.TotalAmount,
            AdvanceAdjusted = c.AdvanceAdjusted,
            NetPayable = c.NetPayable,
            PaymentReference = c.PaymentReference,
            PaidAt = c.PaidAt,
            HasPolicyViolation = c.Items.Any(i => i.IsPolicyViolation),
            RowVersion = Convert.ToBase64String(c.RowVersion),
            CreatedAt = c.CreatedAt,
            Items = c.Items.OrderBy(i => i.ExpenseDate).ThenBy(i => i.Id).Select(i => i.ToDto()).ToList(),
            Approvals = c.ApprovalSteps.OrderBy(a => a.Sequence).Select(a => a.ToDto()).ToList()
        };

        public static ExpenseItemDto ToDto(this ExpenseItem i) => new()
        {
            Id = i.Id,
            Category = i.Category,
            ExpenseDate = i.ExpenseDate,
            Amount = i.Amount,
            Currency = i.Currency,
            ExchangeRate = i.ExchangeRate,
            AmountInBase = i.AmountInBase,
            Vendor = i.Vendor,
            Description = i.Description,
            IsPolicyViolation = i.IsPolicyViolation,
            HasReceipt = !string.IsNullOrEmpty(i.ReceiptPath)   // the stored path is never exposed
        };
    }
}
