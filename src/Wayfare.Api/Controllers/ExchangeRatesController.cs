using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Interfaces;
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Api.Controllers
{
    [ApiController]
    [Route("api/exchange-rates")]
    [Authorize]
    public class ExchangeRatesController(IExchangeRateService service) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<List<ExchangeRateDto>>> GetAll(CancellationToken ct) =>
            Ok(await service.GetAllAsync(ct));

        [HttpPut("{currency}")]
        [Authorize(Roles = Roles.Finance + "," + Roles.Admin)]
        public async Task<ActionResult<ExchangeRateDto>> Set(string currency, ExchangeRateSetDto dto, CancellationToken ct) =>
            Ok(await service.SetAsync(currency, dto, ct));
    }
}
