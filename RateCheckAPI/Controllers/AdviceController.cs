using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RateCheckAPI.Models;
using RateCheckAPI.Services;

namespace RateCheckAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class AdviceController : ControllerBase
    {
        private readonly CurrencyService _currencyService;

        public AdviceController(CurrencyService currencyService)
        {
            _currencyService = currencyService;
        }

        /// <summary>
        /// Получить курсы валют
        /// </summary>
        [HttpGet("rates")]
        [ProducesResponseType(typeof(Dictionary<string, decimal>), StatusCodes.Status200OK)]
        [EndpointSummary("Получить курсы валют")]
        [EndpointDescription("Возвращает актуальные курсы USD, CNY, AED в рублях по данным ЦБ РФ.")]
        public async Task<IActionResult> GetRates()
        {
            var rates = await _currencyService.GetRatesAsync();
            var supported = new Dictionary<string, decimal>
            {
                { "USD", rates.GetValueOrDefault("USD") },
                { "CNY", rates.GetValueOrDefault("CNY") },
                { "AED", rates.GetValueOrDefault("AED") }
            };
            return Ok(supported);
        }

        /// <summary>
        /// Рассчитать самую выгодную страну для покупки
        /// </summary>
        [HttpPost("calculate")]
        [ProducesResponseType(typeof(AdviceResult), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [EndpointSummary("Рассчитать выгодную страну для покупки")]
        [EndpointDescription("Принимает цены в РФ и за рубежом, пересчитывает в рубли, ранжирует страны и возвращает рекомендацию.")]
        public async Task<IActionResult> Calculate([FromBody] AdviceRequest request)
        {
            if (request == null || request.ForeignOffers == null || !request.ForeignOffers.Any())
                return BadRequest("Некорректные данные запроса.");

            var rates = await _currencyService.GetRatesAsync();
            var result = new AdviceResult { ItemName = request.ItemName };

            foreach (var offer in request.ForeignOffers)
            {
                if (!rates.ContainsKey(offer.Currency))
                    return BadRequest($"Валюта {offer.Currency} не поддерживается.");

                decimal rate = rates[offer.Currency];
                decimal priceInRub = offer.Price * rate;
                decimal savingsPercent = (request.RussiaPrice - priceInRub) / request.RussiaPrice * 100;

                result.Comparison.Add(new CountryComparison
                {
                    Country = offer.Country,
                    PriceRub = Math.Round(priceInRub, 2),
                    SavingsPercent = Math.Round(savingsPercent, 2)
                });
            }

            var sorted = result.Comparison.OrderByDescending(c => c.SavingsPercent).ToList();
            for (int i = 0; i < sorted.Count; i++)
                sorted[i].Rank = i + 1;
            result.Comparison = sorted;

            var best = sorted.First();
            result.BestCountry = best.Country;

            if (best.SavingsPercent > 0)
                result.Recommendation = $"Выгоднее всего покупать в {best.Country}. Экономия {best.SavingsPercent}%.";
            else
            {
                result.Recommendation = "Покупка за границей невыгодна, в РФ дешевле.";
                result.BestCountry = "РФ";
            }

            return Ok(result);
        }
    }
}