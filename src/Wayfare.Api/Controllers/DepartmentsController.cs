using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Interfaces;

namespace Wayfare.Api.Controllers
{
    [ApiController]
    [Route("api/departments")]
    [Authorize]
    public class DepartmentsController(IDepartmentAdminService service) : ControllerBase
    {
        private const string AdminOrFinance = Roles.Admin + "," + Roles.Finance;

        // Id and name only, for dropdowns. Open to every signed-in user.
        [HttpGet("lookup")]
        public async Task<ActionResult<List<DepartmentLookupDto>>> Lookup(CancellationToken ct) =>
            Ok(await service.GetLookupAsync(ct));

        [HttpGet]
        [Authorize(Roles = AdminOrFinance)]
        public async Task<ActionResult<List<DepartmentDto>>> GetAll(CancellationToken ct) =>
            Ok(await service.GetAllAsync(ct));

        [HttpGet("{id:int}")]
        [Authorize(Roles = AdminOrFinance)]
        public async Task<ActionResult<DepartmentDto>> Get(int id, CancellationToken ct) =>
            Ok(await service.GetAsync(id, ct));

        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public async Task<ActionResult<DepartmentDto>> Create(DepartmentCreateDto dto, CancellationToken ct)
        {
            var created = await service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.Admin)]
        public async Task<ActionResult<DepartmentDto>> Update(int id, DepartmentUpdateDto dto, CancellationToken ct) =>
            Ok(await service.UpdateAsync(id, dto, ct));
    }
}
