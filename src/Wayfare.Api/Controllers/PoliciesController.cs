using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Interfaces;

namespace Wayfare.Api.Controllers
{
    [ApiController]
    [Route("api/policies")]
    [Authorize(Roles = Roles.Admin)]
    public class PoliciesController(IPolicyAdminService service) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<List<PolicyDto>>> GetAll([FromQuery] PolicyQuery query, CancellationToken ct) =>
            Ok(await service.GetAllAsync(query, ct));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<PolicyDto>> Get(int id, CancellationToken ct) =>
            Ok(await service.GetAsync(id, ct));

        [HttpPost]
        public async Task<ActionResult<PolicyDto>> Create(PolicyCreateDto dto, CancellationToken ct)
        {
            var created = await service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<PolicyDto>> Update(int id, PolicyUpdateDto dto, CancellationToken ct) =>
            Ok(await service.UpdateAsync(id, dto, ct));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            await service.DeleteAsync(id, ct);
            return NoContent();
        }
    }
}
