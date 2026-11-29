using FluentValidation;
using Moq;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Business.Services;
using Wayfare.Business.Validators;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class UserAdminServiceTests
    {
        private const int TargetId = 10, ActingId = 99, ManagerId = 3;
        private static readonly DateTimeOffset Now = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

        private readonly Mock<IUserAdminRepository> _users = new();
        private readonly Mock<IEmployeeRepository> _employees = new();
        private readonly Mock<IDepartmentRepository> _departments = new();
        private readonly Mock<IPolicyRepository> _policies = new();
        private readonly Mock<IIdentityGateway> _identity = new();
        private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
        private readonly UserAdminService _sut;

        public UserAdminServiceTests()
        {
            _sut = new UserAdminService(
                _users.Object, _employees.Object, _departments.Object, _policies.Object,
                _identity.Object, _refreshTokens.Object,
                new UserCreateValidator(), new UserUpdateValidator(), new UserResetPasswordValidator(),
                new FixedTimeProvider(Now));

            // Any department/grade without an explicit setup has no policy, like the real repository's empty list.
            _policies.Setup(p => p.GetCandidatesAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                     .ReturnsAsync(new List<TravelPolicy>());

            // Defaults: department 1 exists, grade G2 has a policy there, manager 3 is active, creating a login gives "uid-1".
            _departments.Setup(d => d.ExistsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _policies.Setup(p => p.GetCandidatesAsync(1, "G2", It.IsAny<CancellationToken>()))
                     .ReturnsAsync(new List<TravelPolicy> { new() { Grade = "G2" } });
            _employees.Setup(e => e.GetByIdAsync(ManagerId, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee { Id = ManagerId, IsActive = true, ManagerId = 2 });
            _identity.Setup(i => i.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                     .ReturnsAsync("uid-1");
            _users.Setup(u => u.GetRowAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
                  .ReturnsAsync(new UserRow
                  {
                      Id = 1,
                      FullName = "Someone",
                      Email = "someone@wayfare.local",
                      DepartmentName = "Engineering",
                      Roles = new List<string> { Roles.Employee },
                      RowVersion = new byte[8]
                  });
        }

        // ---------- helpers ----------

        private static UserCreateDto NewUser() => new()
        {
            EmployeeCode = "e100",
            FullName = " New Person ",
            Email = "New@Wayfare.local",
            Grade = "g2",
            DepartmentId = 1,
            ManagerId = ManagerId,
            Roles = new List<string> { Roles.Employee },
            Password = "Passw0rd!x"
        };

        private static UserUpdateDto Edit(params string[] roles) => new()
        {
            FullName = "New Name",
            Grade = "g2",
            DepartmentId = 1,
            ManagerId = null,
            Roles = roles.Length == 0 ? new List<string> { Roles.Employee } : roles.ToList(),
            RowVersion = Convert.ToBase64String(new byte[8])
        };

        private Employee Existing(bool active = true)
        {
            var employee = new Employee
            {
                Id = TargetId,
                IdentityUserId = "uid-10",
                IsActive = active,
                DepartmentId = 1,
                Grade = "G2",
                FullName = "Old Name",
                RowVersion = new byte[8]
            };
            _users.Setup(u => u.GetForUpdateAsync(TargetId, It.IsAny<CancellationToken>())).ReturnsAsync(employee);
            _identity.Setup(i => i.GetRolesAsync("uid-10", It.IsAny<CancellationToken>()))
                     .ReturnsAsync(new[] { Roles.Employee });
            return employee;
        }

        private void RolesOf(params string[] roles) =>
            _identity.Setup(i => i.GetRolesAsync("uid-10", It.IsAny<CancellationToken>())).ReturnsAsync(roles);

        // ====================================================== create

        [Fact]
        public async Task Create_Valid_CreatesLoginRolesAndEmployee()
        {
            Employee? added = null;
            _users.Setup(u => u.AddAsync(It.IsAny<Employee>(), It.IsAny<CancellationToken>()))
                  .Callback<Employee, CancellationToken>((e, _) => added = e)
                  .Returns(Task.CompletedTask);

            await _sut.CreateAsync(NewUser(), default);

            Assert.Equal("new@wayfare.local", added!.Email);
            Assert.Equal("E100", added.EmployeeCode);
            Assert.Equal("G2", added.Grade);
            Assert.Equal("New Person", added.FullName);
            Assert.Equal("uid-1", added.IdentityUserId);
            _identity.Verify(i => i.SetRolesAsync("uid-1", It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Create_DuplicateEmail_IsRejectedBeforeAnyLoginIsCreated()
        {
            _users.Setup(u => u.EmailExistsAsync("new@wayfare.local", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(NewUser(), default));
            _identity.Verify(i => i.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Create_DuplicateEmployeeCode_IsRejected()
        {
            _users.Setup(u => u.CodeExistsAsync("E100", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(NewUser(), default));
        }

        [Fact]
        public async Task Create_GradeWithoutPolicy_IsRejected()
        {
            var dto = NewUser();
            dto.Grade = "G9";

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(dto, default));
        }

        [Fact]
        public async Task Create_UnknownDepartment_ThrowsNotFound()
        {
            var dto = NewUser();
            dto.DepartmentId = 7;

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(dto, default));
        }

        [Fact]
        public async Task Create_InactiveManager_IsRejected()
        {
            _employees.Setup(e => e.GetByIdAsync(ManagerId, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee { Id = ManagerId, IsActive = false });

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(NewUser(), default));
        }

        [Fact]
        public async Task Create_UnknownRole_FailsValidation()
        {
            var dto = NewUser();
            dto.Roles = new List<string> { "Wizard" };

            await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(dto, default));
        }

        [Fact]
        public async Task Create_WhenEmployeeSaveFails_RemovesTheLoginAgain()
        {
            _users.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                  .ThrowsAsync(new InvalidOperationException("db down"));

            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateAsync(NewUser(), default));

            _users.Verify(u => u.Detach(It.IsAny<Employee>()), Times.Once);
            _identity.Verify(i => i.DeleteUserAsync("uid-1", It.IsAny<CancellationToken>()), Times.Once);
        }

        // ====================================================== update

        [Fact]
        public async Task Update_ManagerWhoReportsToTheEmployee_IsRejectedAsALoop()
        {
            Existing();
            _employees.Setup(e => e.GetByIdAsync(11, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee { Id = 11, IsActive = true, ManagerId = TargetId });
            var dto = Edit();
            dto.ManagerId = 11;

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(ActingId, TargetId, dto, default));
        }

        [Fact]
        public async Task Update_EmployeeAsTheirOwnManager_IsRejected()
        {
            Existing();
            var dto = Edit();
            dto.ManagerId = TargetId;

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(ActingId, TargetId, dto, default));
        }

        [Fact]
        public async Task Update_RemovingYourOwnAdminRole_IsRejected()
        {
            Existing();
            RolesOf(Roles.Admin);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(TargetId, TargetId, Edit(Roles.Employee), default));
            _users.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Update_RemovingAdminFromTheLastActiveAdmin_IsRejected()
        {
            Existing();
            RolesOf(Roles.Admin);
            _users.Setup(u => u.CountActiveInRoleAsync(Roles.Admin, TargetId, It.IsAny<CancellationToken>())).ReturnsAsync(0);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(ActingId, TargetId, Edit(Roles.Employee), default));
        }

        [Fact]
        public async Task Update_MovingADepartmentHeadToAnotherDepartment_IsRejected()
        {
            Existing();
            _departments.Setup(d => d.ExistsAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            _policies.Setup(p => p.GetCandidatesAsync(2, "G2", It.IsAny<CancellationToken>()))
                     .ReturnsAsync(new List<TravelPolicy> { new() });
            _employees.Setup(e => e.GetDepartmentIdHeadedByAsync(TargetId, It.IsAny<CancellationToken>())).ReturnsAsync(1);
            var dto = Edit();
            dto.DepartmentId = 2;

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(ActingId, TargetId, dto, default));
        }

        [Fact]
        public async Task Update_ChangesFieldsAndRoles()
        {
            var employee = Existing();

            await _sut.UpdateAsync(ActingId, TargetId, Edit(Roles.Manager), default);

            Assert.Equal("New Name", employee.FullName);
            Assert.Equal("G2", employee.Grade);
            _users.Verify(u => u.SetOriginalRowVersion(employee, It.IsAny<byte[]>()), Times.Once);
            _identity.Verify(i => i.SetRolesAsync("uid-10",
                It.Is<IReadOnlyCollection<string>>(r => r.Single() == Roles.Manager), It.IsAny<CancellationToken>()), Times.Once);
        }

        // ====================================================== deactivate / activate

        [Fact]
        public async Task Deactivate_Yourself_IsRejected()
        {
            Existing();

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeactivateAsync(TargetId, TargetId, default));
        }

        [Fact]
        public async Task Deactivate_ADepartmentHead_IsRejected()
        {
            Existing();
            _employees.Setup(e => e.GetDepartmentIdHeadedByAsync(TargetId, It.IsAny<CancellationToken>())).ReturnsAsync(1);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeactivateAsync(ActingId, TargetId, default));
        }

        [Fact]
        public async Task Deactivate_WithActiveDirectReports_IsRejected()
        {
            Existing();
            _users.Setup(u => u.CountActiveDirectReportsAsync(TargetId, It.IsAny<CancellationToken>())).ReturnsAsync(2);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeactivateAsync(ActingId, TargetId, default));
        }

        [Fact]
        public async Task Deactivate_TheLastActiveAdmin_IsRejected()
        {
            Existing();
            RolesOf(Roles.Admin);
            _users.Setup(u => u.CountActiveInRoleAsync(Roles.Admin, TargetId, It.IsAny<CancellationToken>())).ReturnsAsync(0);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeactivateAsync(ActingId, TargetId, default));
        }

        [Fact]
        public async Task Deactivate_Valid_DeactivatesAndRevokesRefreshTokens()
        {
            var employee = Existing();

            await _sut.DeactivateAsync(ActingId, TargetId, default);

            Assert.False(employee.IsActive);
            _users.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
            _refreshTokens.Verify(r => r.RevokeAllForUserAsync("uid-10", Now.UtcDateTime, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Activate_ReactivatesAnInactiveEmployee()
        {
            var employee = Existing(active: false);

            await _sut.ActivateAsync(TargetId, default);

            Assert.True(employee.IsActive);
            _users.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        // ====================================================== password reset

        [Fact]
        public async Task ResetPassword_UpdatesLoginAndRevokesRefreshTokens()
        {
            Existing();

            await _sut.ResetPasswordAsync(TargetId, new UserResetPasswordDto { NewPassword = "NewPassw0rd!" }, default);

            _identity.Verify(i => i.ResetPasswordAsync("uid-10", "NewPassw0rd!", It.IsAny<CancellationToken>()), Times.Once);
            _refreshTokens.Verify(r => r.RevokeAllForUserAsync("uid-10", Now.UtcDateTime, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ResetPassword_TooShort_FailsValidation()
        {
            Existing();

            await Assert.ThrowsAsync<ValidationException>(
                () => _sut.ResetPasswordAsync(TargetId, new UserResetPasswordDto { NewPassword = "abc" }, default));
        }
    }
}
