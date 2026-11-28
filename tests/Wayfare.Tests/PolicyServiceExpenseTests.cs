using System;
using System.Collections.Generic;
using System.Text;
using Moq;
using Wayfare.Business.Services;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class PolicyServiceExpenseTests
    {
        private readonly PolicyService _sut = new(
        new Mock<IPolicyRepository>().Object,
        new FixedTimeProvider(new DateTimeOffset(2026, 11, 26, 9, 0, 0, TimeSpan.Zero)));

        private static TravelPolicy Policy() => new()
        {
            Grade = "G2",
            MaxHotelPerNight = 4500,
            MaxMealPerDay = 1200,
            MaxLocalTransportPerDay = 1000
        };

        private static ExpenseItem Item(ExpenseCategory category, decimal amount, int day = 22, decimal rate = 1m) => new()
        {
            Category = category,
            Amount = amount,
            ExchangeRate = rate,
            ExpenseDate = new DateTime(2026, 11, day)
        };

        [Fact]
        public void Lodging_AboveNightlyLimit_IsFlagged()
        {
            var items = new[] { Item(ExpenseCategory.Lodging, 6000) };

            Assert.Equal(1, _sut.FlagExpenseItems(items, Policy()));
            Assert.True(items[0].IsPolicyViolation);
        }

        [Fact]
        public void Lodging_WithinLimit_IsNotFlagged()
        {
            var items = new[] { Item(ExpenseCategory.Lodging, 4000) };

            Assert.Equal(0, _sut.FlagExpenseItems(items, Policy()));
        }

        [Fact]
        public void Meals_DailyTotalOverLimit_FlagsEveryMealThatDayOnly()
        {
            var day22a = Item(ExpenseCategory.Meals, 600, day: 22);
            var day22b = Item(ExpenseCategory.Meals, 700, day: 22);   // 1300 > 1200
            var day23 = Item(ExpenseCategory.Meals, 500, day: 23);

            var flagged = _sut.FlagExpenseItems(new[] { day22a, day22b, day23 }, Policy());

            Assert.Equal(2, flagged);
            Assert.False(day23.IsPolicyViolation);
        }

        [Fact]
        public void LocalTransport_DailyTotalOverLimit_IsFlagged()
        {
            var items = new[]
            {
            Item(ExpenseCategory.LocalTransport, 600), Item(ExpenseCategory.LocalTransport, 500)   // 1100 > 1000
        };

            Assert.Equal(2, _sut.FlagExpenseItems(items, Policy()));
        }

        [Fact]
        public void ForeignCurrency_IsComparedInBaseCurrency()
        {
            // 60 USD at 83.5 = 5010 INR, above the 4500 nightly limit
            var items = new[] { Item(ExpenseCategory.Lodging, 60, rate: 83.5m) };

            Assert.Equal(1, _sut.FlagExpenseItems(items, Policy()));
        }

        [Fact]
        public void ReEvaluation_ClearsStaleFlags()
        {
            var item = Item(ExpenseCategory.Meals, 100);
            item.IsPolicyViolation = true;

            _sut.FlagExpenseItems(new[] { item }, Policy());

            Assert.False(item.IsPolicyViolation);
        }

        [Fact]
        public void CategoriesWithoutLimits_AreNeverFlagged()
        {
            var items = new[] { Item(ExpenseCategory.Airfare, 90000) };

            Assert.Equal(0, _sut.FlagExpenseItems(items, Policy()));
        }
    }
}
