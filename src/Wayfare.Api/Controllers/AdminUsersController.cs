using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Api.Extensions;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Interfaces;
namespace Wayfare.Api.Controllers
{
    [ApiController]
    [Route("api/admin/users")]
    [Authorize(Roles = Roles.Admin)]
    public class AdminUsersController(IUserAdminService service) : ControllerBase
    {
        // The valid role names, for the role picker.
        [HttpGet("roles")]
        public ActionResult<string[]> RoleNames() => Ok(Roles.All);

        [HttpGet]
        public async Task<ActionResult<PagedResult<UserDto>>> GetPage([FromQuery] UserQuery query, CancellationToken ct) =>
            Ok(await service.GetPageAsync(query, ct));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<UserDto>> Get(int id, CancellationToken ct) =>
            Ok(await service.GetAsync(id, ct));

        [HttpPost]
        public async Task<ActionResult<UserDto>> Create(UserCreateDto dto, CancellationToken ct)
        {
            var created = await service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<UserDto>> Update(int id, UserUpdateDto dto, CancellationToken ct) =>
            Ok(await service.UpdateAsync(User.GetEmployeeId(), id, dto, ct));

        [HttpPost("{id:int}/deactivate")]
        public async Task<ActionResult<UserDto>> Deactivate(int id, CancellationToken ct) =>
            Ok(await service.DeactivateAsync(User.GetEmployeeId(), id, ct));

        [HttpPost("{id:int}/activate")]
        public async Task<ActionResult<UserDto>> Activate(int id, CancellationToken ct) =>
            Ok(await service.ActivateAsync(id, ct));

        [HttpPost("{id:int}/reset-password")]
        public async Task<IActionResult> ResetPassword(int id, UserResetPasswordDto dto, CancellationToken ct)
        {
            await service.ResetPasswordAsync(id, dto, ct);
            return NoContent();
        }
    }
}
