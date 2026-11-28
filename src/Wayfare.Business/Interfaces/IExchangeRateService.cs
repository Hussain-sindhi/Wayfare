using System;
using System.Collections.Generic;
using System.Text;
using Wayfare.Business.Dtos;
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Business.Interfaces
{
    public interface IExchangeRateService
    {
        Task<List<ExchangeRateDto>> GetAllAsync(CancellationToken ct = default);
        Task<ExchangeRateDto> SetAsync(string currency, ExchangeRateSetDto dto, CancellationToken ct = default);
    }
}
