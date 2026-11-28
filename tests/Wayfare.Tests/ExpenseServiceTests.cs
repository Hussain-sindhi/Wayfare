using Moq;
using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Business.Services;
using Wayfare.Business.Validators;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Tests
{
    public class ExpenseServiceTests
    {
        private const int OwnerId = 10;
        private static readonly DateTimeOffset Now = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

        private readonly Mock<IExpenseClaimRepository> _claims = new();
        private readonly Mock<ITravelRequestRepository> _travel = new();
        private readonly Mock<IEmployeeRepository> _employees = new();
        private readonly Mock<IExchangeRateRepository> _rates = new();
        private readonly Mock<IPolicyRepository> _policyRepo = new();
        private readonly Mock<IFileStorage> _storage = new();
        private readonly ExpenseClaimService _sut;

        public ExpenseServiceTests()
        {
            var time = new FixedTimeProvider(Now);
            _sut = new ExpenseClaimService(
                _claims.Object, _travel.Object, _employees.Object, _rates.Object,
                new PolicyService(_policyRepo.Object, time), _storage.Object, new ExpenseItemSaveValidator(), time);

            _employees.Setup(e => e.GetByIdAsync(OwnerId, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee { Id = OwnerId, DepartmentId = 1, Grade = "G2" });
            _policyRepo.Setup(p => p.GetCandidatesAsync(1, "G2", It.IsAny<CancellationToken>()))
                       .ReturnsAsync(new List<TravelPolicy>
                       {
                       new() { DepartmentId = null, Grade = "G2", MaxHotelPerNight = 4500, MaxMealPerDay = 1200, MaxLocalTransportPerDay = 1000 }
                       });
            _storage.Setup(s => s.SaveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync("claims/1/abc.pdf");
        }

        // ---------- helpers ----------

        private static TravelRequest Trip(RequestStatus status = RequestStatus.Approved) => new()
        {
            Id = 7,
            EmployeeId = OwnerId,
            RequestNumber = "TR-2026-000007",
            Status = status,
            AdvanceRequested = 5000,
            StartDate = new DateTime(2026, 11, 20),
            EndDate = new DateTime(2026, 11, 24),
            RowVersion = new byte[8]
        };

        private ExpenseClaim Claim(ClaimStatus status = ClaimStatus.Draft, params ExpenseItem[] items)
        {
            var claim = new ExpenseClaim
            {
                Id = 1,
                ClaimNumber = "EC-2026-000001",
                EmployeeId = OwnerId,
                TravelRequestId = 7,
                Status = status,
                RowVersion = new byte[8],
                TravelRequest = new TravelRequest
                {
                    Id = 7,
                    RequestNumber = "TR-2026-000007",
                    StartDate = new DateTime(2026, 11, 20),
                    EndDate = new DateTime(2026, 11, 24)
                }
            };
            foreach (var item in items) claim.Items.Add(item);

            _claims.Setup(c => c.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(claim);
            return claim;
        }

        private static ExpenseItemSaveDto NewItem(ExpenseCategory category, decimal amount, string currency = "INR", int day = 22) => new()
        {
            Category = category,
            Amount = amount,
            Currency = currency,
            ExpenseDate = new DateTime(2026, 11, day),
            Vendor = "Test vendor"
        };

        private static readonly byte[] PdfBytes = { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31 };

        // ======================= create =============================== 

        [Fact]
        public async Task Create_ForApprovedTrip_CopiesAdvanceAndFormatsNumber()
        {
            _travel.Setup(t => t.GetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(Trip());
            _claims.Setup(c => c.NextClaimSequenceAsync(It.IsAny<CancellationToken>())).ReturnsAsync(12L);

            var dto = await _sut.CreateAsync(OwnerId, new ExpenseClaimCreateDto { TravelRequestId = 7 }, default);

            Assert.Equal("EC-2026-000012", dto.ClaimNumber);
            Assert.Equal(5000m, dto.AdvanceAdjusted);
            Assert.Equal(ClaimStatus.Draft, dto.Status);
            _claims.Verify(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Create_WhenTripNotApproved_IsRejected()
        {
            _travel.Setup(t => t.GetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(Trip(RequestStatus.InApproval));

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.CreateAsync(OwnerId, new ExpenseClaimCreateDto { TravelRequestId = 7 }, default));
        }

        [Fact]
        public async Task Create_ForSomeoneElsesTrip_IsForbidden()
        {
            _travel.Setup(t => t.GetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(Trip());

            await Assert.ThrowsAsync<ForbiddenException>(
                () => _sut.CreateAsync(99, new ExpenseClaimCreateDto { TravelRequestId = 7 }, default));
        }

        [Fact]
        public async Task Create_WhenTripAlreadyHasActiveClaim_IsRejected()
        {
            _travel.Setup(t => t.GetByIdAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(Trip());
            _claims.Setup(c => c.HasActiveClaimAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.CreateAsync(OwnerId, new ExpenseClaimCreateDto { TravelRequestId = 7 }, default));
        }

        // ======================== add item ============================== 

        [Fact]
        public async Task AddItem_InBaseCurrency_UsesRateOneAndUpdatesTotal()
        {
            Claim();

            var dto = await _sut.AddItemAsync(OwnerId, 1, NewItem(ExpenseCategory.Meals, 800), null, default);

            Assert.Equal(800m, dto.TotalAmount);
            Assert.Equal(1m, dto.Items.Single().ExchangeRate);
        }

        [Fact]
        public async Task AddItem_ForeignCurrency_UsesRateFromTable()
        {
            Claim();
            _rates.Setup(r => r.GetAsync("USD", It.IsAny<CancellationToken>()))
                  .ReturnsAsync(new ExchangeRate { Currency = "USD", RateToBase = 83.5m });

            var dto = await _sut.AddItemAsync(OwnerId, 1, NewItem(ExpenseCategory.Miscellaneous, 20, "USD"), null, default);

            var item = dto.Items.Single();
            Assert.Equal(83.5m, item.ExchangeRate);
            Assert.Equal(1670m, item.AmountInBase);
            Assert.Equal(1670m, dto.TotalAmount);
        }

        [Fact]
        public async Task AddItem_CurrencyWithoutRate_IsRejected()
        {
            Claim();

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.AddItemAsync(OwnerId, 1, NewItem(ExpenseCategory.Meals, 50, "GBP"), null, default));
        }

        [Fact]
        public async Task AddItem_OverDailyMealLimit_IsFlagged()
        {
            Claim();

            var dto = await _sut.AddItemAsync(OwnerId, 1, NewItem(ExpenseCategory.Meals, 1500), null, default);

            Assert.True(dto.Items.Single().IsPolicyViolation);
            Assert.True(dto.HasPolicyViolation);
        }

        [Fact]
        public async Task AddItem_FutureDate_IsRejected()
        {
            Claim();

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.AddItemAsync(OwnerId, 1, NewItem(ExpenseCategory.Meals, 500, day: 27), null, default));
        }

        [Fact]
        public async Task AddItem_TooLongBeforeTrip_IsRejected()
        {
            Claim();
            var item = NewItem(ExpenseCategory.Meals, 500);
            item.ExpenseDate = new DateTime(2026, 10, 1);   // trip starts 20 Nov; the window opens 21 Oct

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.AddItemAsync(OwnerId, 1, item, null, default));
        }

        [Fact]
        public async Task AddItem_ReceiptThatIsNotReallyAPdf_IsRejectedAndNotStored()
        {
            Claim();
            var fake = new ReceiptUpload(Encoding.UTF8.GetBytes("this is just text"), "bill.pdf");

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.AddItemAsync(OwnerId, 1, NewItem(ExpenseCategory.Meals, 500), fake, default));

            _storage.Verify(s => s.SaveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task AddItem_ReceiptWithDisallowedExtension_IsRejected()
        {
            Claim();
            var txt = new ReceiptUpload(PdfBytes, "notes.txt");

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.AddItemAsync(OwnerId, 1, NewItem(ExpenseCategory.Meals, 500), txt, default));
        }

        [Fact]
        public async Task AddItem_ValidReceipt_IsStoredAndMarked()
        {
            Claim();

            var dto = await _sut.AddItemAsync(OwnerId, 1, NewItem(ExpenseCategory.Meals, 500),
                new ReceiptUpload(PdfBytes, "bill.pdf"), default);

            Assert.True(dto.Items.Single().HasReceipt);
            _storage.Verify(s => s.SaveAsync("claims/1", ".pdf", It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task AddItem_WhenDatabaseSaveFails_DeletesTheStoredFile()
        {
            Claim();
            _claims.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()))
                   .ThrowsAsync(new InvalidOperationException("db down"));

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _sut.AddItemAsync(OwnerId, 1, NewItem(ExpenseCategory.Meals, 500),
                    new ReceiptUpload(PdfBytes, "bill.pdf"), default));

            _storage.Verify(s => s.DeleteAsync("claims/1/abc.pdf", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task AddItem_WhenClaimNotDraft_IsRejected()
        {
            Claim(ClaimStatus.InApproval);

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.AddItemAsync(OwnerId, 1, NewItem(ExpenseCategory.Meals, 500), null, default));
        }

        // ===================== remove item ================================= 

        [Fact]
        public async Task RemoveItem_RecalculatesTotal()
        {
            Claim(ClaimStatus.Draft,
                new ExpenseItem { Id = 1, Category = ExpenseCategory.Meals, Amount = 800, ExchangeRate = 1m, ExpenseDate = new DateTime(2026, 11, 22) },
                new ExpenseItem { Id = 2, Category = ExpenseCategory.Meals, Amount = 500, ExchangeRate = 1m, ExpenseDate = new DateTime(2026, 11, 22) });

            var dto = await _sut.RemoveItemAsync(OwnerId, 1, 1, default);

            Assert.Equal(500m, dto.TotalAmount);
            Assert.Single(dto.Items);
        }

        // ======================== visibility ============================== 

        [Fact]
        public async Task Get_ByUnrelatedEmployee_IsForbidden()
        {
            Claim();

            await Assert.ThrowsAsync<ForbiddenException>(() => _sut.GetAsync(99, false, 1, default));
        }

        [Fact]
        public async Task Get_ByAssignedApprover_IsAllowed()
        {
            var claim = Claim();
            claim.ApprovalSteps.Add(new ApprovalStep { Id = 1, Sequence = 1, ApproverId = 3 });

            var dto = await _sut.GetAsync(3, false, 1, default);

            Assert.Equal(1, dto.Id);
        }

        [Fact]
        public async Task Get_ByFinance_IsAllowedWithoutAssignment()
        {
            Claim();

            var dto = await _sut.GetAsync(55, true, 1, default);

            Assert.Equal(1, dto.Id);
        }
    }
}
