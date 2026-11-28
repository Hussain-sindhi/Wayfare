using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Wayfare.Business.Constants;
using Wayfare.Business.Dtos;
using Wayfare.Business.Exceptions;
using Wayfare.Business.Interfaces;
using Wayfare.Data.Entities;
using Wayfare.Data.Repositories;
using static Wayfare.Business.Dtos.ExpenseDtos;

namespace Wayfare.Business.Services
{
    public class ExchangeRateService(
    IExchangeRateRepository rates,
    IValidator<ExchangeRateSetDto> validator) : IExchangeRateService
    {
        public async Task<List<ExchangeRateDto>> GetAllAsync(CancellationToken ct = default) =>
            (await rates.GetAllAsync(ct)).Select(ToDto).ToList();

        public async Task<ExchangeRateDto> SetAsync(string currency, ExchangeRateSetDto dto, CancellationToken ct = default)
        {
            currency = currency.Trim().ToUpperInvariant();
            if (!Regex.IsMatch(currency, "^[A-Z]{3}$"))
                throw new BusinessRuleException("Currency must be a 3-letter ISO code such as USD.");
            if (currency == Limits.BaseCurrency)
                throw new BusinessRuleException($"{Limits.BaseCurrency} is the base currency; its rate is always 1.");

            await validator.ValidateAndThrowAsync(dto, ct);

            var rate = await rates.GetAsync(currency, ct);
            if (rate is null)
            {
                rate = new ExchangeRate { Currency = currency, RateToBase = dto.RateToBase };
                await rates.AddAsync(rate, ct);
            }
            else
            {
                rate.RateToBase = dto.RateToBase;   // existing claim items keep the rate they were created with
            }

            await rates.SaveChangesAsync(ct);
            return ToDto(rate);
        }

        private static ExchangeRateDto ToDto(ExchangeRate r) => new()
        {
            Currency = r.Currency,
            RateToBase = r.RateToBase,
            UpdatedAt = r.UpdatedAt ?? r.CreatedAt
        };
    }
}
