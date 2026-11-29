using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;

namespace Wayfare.Business.Interfaces
{
    public interface IPolicyAdminService
    {
        Task<List<PolicyDto>> GetAllAsync(PolicyQuery query, CancellationToken ct = default);
        Task<PolicyDto> GetAsync(int id, CancellationToken ct = default);
        Task<PolicyDto> CreateAsync(PolicyCreateDto dto, CancellationToken ct = default);
        Task<PolicyDto> UpdateAsync(int id, PolicyUpdateDto dto, CancellationToken ct = default);
        Task DeleteAsync(int id, CancellationToken ct = default);
    }

    public interface IDepartmentAdminService
    {
        Task<List<DepartmentDto>> GetAllAsync(CancellationToken ct = default);
        Task<List<DepartmentLookupDto>> GetLookupAsync(CancellationToken ct = default);
        Task<DepartmentDto> GetAsync(int id, CancellationToken ct = default);
        Task<DepartmentDto> CreateAsync(DepartmentCreateDto dto, CancellationToken ct = default);
        Task<DepartmentDto> UpdateAsync(int id, DepartmentUpdateDto dto, CancellationToken ct = default);
    }

    public interface IUserAdminService
    {
        Task<PagedResult<UserDto>> GetPageAsync(UserQuery query, CancellationToken ct = default);
        Task<UserDto> GetAsync(int id, CancellationToken ct = default);
        Task<UserDto> CreateAsync(UserCreateDto dto, CancellationToken ct = default);
        Task<UserDto> UpdateAsync(int actingEmployeeId, int id, UserUpdateDto dto, CancellationToken ct = default);
        Task<UserDto> DeactivateAsync(int actingEmployeeId, int id, CancellationToken ct = default);
        Task<UserDto> ActivateAsync(int id, CancellationToken ct = default);
        Task ResetPasswordAsync(int id, UserResetPasswordDto dto, CancellationToken ct = default);
    }
}
