using Moq;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Services;
using Wayfare.Business.Validators;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;

namespace Wayfare.Tests
{
    public class DepartmentAdminServiceTests
    {
        private readonly Mock<IDepartmentRepository> _departments = new();
        private readonly Mock<IEmployeeRepository> _employees = new();
        private readonly DepartmentAdminService _sut;

        public DepartmentAdminServiceTests() =>
            _sut = new DepartmentAdminService(_departments.Object, _employees.Object,
                new DepartmentCreateValidator(), new DepartmentUpdateValidator());

        private Department Existing()
        {
            var department = new Department { Id = 1, Name = "Engineering", CostCenter = "ENG-100", RowVersion = new byte[8] };
            _departments.Setup(d => d.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(department);
            return department;
        }

        private static DepartmentUpdateDto Update(int? headId) => new()
        {
            Name = "Engineering",
            CostCenter = "eng-100",
            AnnualTravelBudget = 2_000_000m,
            HeadEmployeeId = headId,
            RowVersion = Convert.ToBase64String(new byte[8])
        };

        private void Person(int id, int departmentId, bool active = true) =>
            _employees.Setup(e => e.GetByIdAsync(id, It.IsAny<CancellationToken>()))
                      .ReturnsAsync(new Employee { Id = id, DepartmentId = departmentId, IsActive = active });

        [Fact]
        public async Task Create_SavesWithTrimmedNameAndUpperCaseCostCenter()
        {
            Department? added = null;
            _departments.Setup(d => d.AddAsync(It.IsAny<Department>(), It.IsAny<CancellationToken>()))
                        .Callback<Department, CancellationToken>((d, _) => added = d)
                        .Returns(Task.CompletedTask);

            await _sut.CreateAsync(new DepartmentCreateDto { Name = " Sales ", CostCenter = "sal-400", AnnualTravelBudget = 100000 }, default);

            Assert.Equal("Sales", added!.Name);
            Assert.Equal("SAL-400", added.CostCenter);
        }

        [Fact]
        public async Task Create_DuplicateName_IsRejected()
        {
            _departments.Setup(d => d.NameExistsAsync("Sales", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.CreateAsync(new DepartmentCreateDto { Name = "Sales", CostCenter = "SAL-400" }, default));
        }

        [Fact]
        public async Task Create_DuplicateCostCenter_IsRejected()
        {
            _departments.Setup(d => d.CostCenterExistsAsync("SAL-400", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => _sut.CreateAsync(new DepartmentCreateDto { Name = "Sales", CostCenter = "SAL-400" }, default));
        }

        [Fact]
        public async Task Update_SetsHeadFromTheSameDepartment()
        {
            var department = Existing();
            Person(5, departmentId: 1);

            await _sut.UpdateAsync(1, Update(headId: 5), default);

            Assert.Equal(5, department.HeadEmployeeId);
            Assert.Equal("ENG-100", department.CostCenter);
            _departments.Verify(d => d.SetOriginalRowVersion(department, It.IsAny<byte[]>()), Times.Once);
        }

        [Fact]
        public async Task Update_HeadFromAnotherDepartment_IsRejected()
        {
            Existing();
            Person(5, departmentId: 2);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(1, Update(headId: 5), default));
        }

        [Fact]
        public async Task Update_InactiveHead_IsRejected()
        {
            Existing();
            Person(5, departmentId: 1, active: false);

            await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(1, Update(headId: 5), default));
        }

        [Fact]
        public async Task Update_UnknownHead_ThrowsNotFound()
        {
            Existing();

            await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateAsync(1, Update(headId: 5), default));
        }

        [Fact]
        public async Task Update_UnknownDepartment_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateAsync(9, Update(headId: null), default));
        }
    }
}
