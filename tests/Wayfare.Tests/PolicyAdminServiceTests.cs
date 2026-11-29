using FluentValidation;
using Moq;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Services;
using Wayfare.Business.Validators;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class PolicyAdminServiceTests
    {
        private readonly Mock<IPolicyRepository> _policies = new();
        private readonly Mock<IDepartmentRepository> _departments = new();
        private readonly PolicyAdminService _sut;

        public PolicyAdminServiceTests() =>
            _sut = new PolicyAdminService(_policies.Object, _departments.Object,
                new PolicyCreateValidator(), new PolicyUpdateValidator());

        private static PolicyCreateDto NewPolicy() => new()
        {
            DepartmentId = null,
            Grade = " g3 ",
            MaxHotelPerNight = 5000,
            MaxMealPerDay = 1500,
            MaxLocalTransportPerDay = 1200,
            AllowedFlightClass = FlightClass.Economy,
            AdvanceBookingDays = 10,
            ManagerOnlyLimit = 50000,
            ExecutiveApprovalAbove = 150000
        };

        private static PolicyUpdateDto Update() => new()
        {
            MaxHotelPerNight = 6000,
            MaxMealPerDay = 1600,
            MaxLocalTransportPerDay = 1300,
            AllowedFlightClass = FlightClass.PremiumEconomy,
            AdvanceBookingDays = 5,
            ManagerOnlyLimit = 60000,
            ExecutiveApprovalAbove = 160000,
            RowVersion = Convert.ToBase64String(new byte[8])
        };

        private TravelPolicy Existing(int? departmentId = null)
        {
            var policy = new TravelPolicy { Id = 1, DepartmentId = departmentId, Grade = "G3", RowVersion = new byte[8] };
            _policies.Setup(p => p.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(policy);
            return policy;
        }

        [Fact]
        public async Task Create_CompanyWide_NormalizesGradeAndSaves()
        {
            TravelPolicy? added = null;
            _policies.Setup(p => p.AddAsync(It.IsAny<TravelPolicy>(), It.IsAny<CancellationToken>()))
                     .Callback<TravelPolicy, CancellationToken>((p, _) => added = p)
                     .Returns(Task.CompletedTask);

            var dto = await _sut.CreateAsync(NewPolicy(), default);

            Assert.Equal("G3", added!.Grade);
            Assert.Null(added.DepartmentId);
            Assert.True(dto.IsCompanyWide);
            _policies.Verify(p => p.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Create_WhenPolicyForSameScopeExists_IsRejected()
        {
            _policies.Setup(p => p.ExistsAsync(null, "G3", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(NewPolicy(), default));
        }

        [Fact]
        public async Task Create_ForUnknownDepartment_ThrowsNotFound()
        {
            var dto = NewPolicy();
            dto.DepartmentId = 9;

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(dto, default));
        }

        [Fact]
        public async Task Create_ManagerLimitAboveExecutiveLimit_FailsValidation()
        {
            var dto = NewPolicy();
            dto.ManagerOnlyLimit = 500000;
            dto.ExecutiveApprovalAbove = 100000;

            await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(dto, default));
        }

        [Fact]
        public async Task Update_ChangesLimitsUsingTheClientsRowVersion()
        {
            var policy = Existing();

            var dto = await _sut.UpdateAsync(1, Update(), default);

            Assert.Equal(6000m, policy.MaxHotelPerNight);
            Assert.Equal(FlightClass.PremiumEconomy, dto.AllowedFlightClass);
            Assert.Equal("G3", policy.Grade);   // scope never changes
            _policies.Verify(p => p.SetOriginalRowVersion(policy, It.IsAny<byte[]>()), Times.Once);
        }

        [Fact]
        public async Task Update_WithMalformedRowVersion_IsRejected()
        {
            Existing();
            var dto = Update();
            dto.RowVersion = "!!!";

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(1, dto, default));
        }

        [Fact]
        public async Task Update_UnknownPolicy_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateAsync(5, Update(), default));
        }

        [Fact]
        public async Task Delete_CompanyWidePolicyStillNeeded_IsRejected()
        {
            var policy = Existing();
            _policies.Setup(p => p.CountEmployeesRelyingOnCompanyPolicyAsync("G3", It.IsAny<CancellationToken>())).ReturnsAsync(3);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeleteAsync(1, default));
            _policies.Verify(p => p.Remove(policy), Times.Never);
        }

        [Fact]
        public async Task Delete_CompanyWidePolicyNobodyNeeds_IsRemoved()
        {
            var policy = Existing();

            await _sut.DeleteAsync(1, default);

            _policies.Verify(p => p.Remove(policy), Times.Once);
            _policies.Verify(p => p.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Delete_DepartmentPolicy_SkipsTheDependencyCheck()
        {
            var policy = Existing(departmentId: 1);

            await _sut.DeleteAsync(1, default);

            _policies.Verify(p => p.Remove(policy), Times.Once);
            _policies.Verify(p => p.CountEmployeesRelyingOnCompanyPolicyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
