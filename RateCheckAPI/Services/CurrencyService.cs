using System.Text.Json;

namespace RateCheckAPI.Services
{
    public class CurrencyService
    {
        private readonly HttpClient _httpClient;
        private Dictionary<string, decimal> _cachedRates = new();
        private DateTime _cacheTime = DateTime.MinValue;
        private readonly TimeSpan _cacheTtl = TimeSpan.FromHours(1);

        private readonly Dictionary<string, decimal> _fallbackRates = new()
        {
            { "USD", 90.0m },
            { "CNY", 12.5m },
            { "AED", 24.5m }
        };

        public CurrencyService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<Dictionary<string, decimal>> GetRatesAsync()
        {
            if (_cachedRates.Count > 0 && DateTime.UtcNow - _cacheTime < _cacheTtl)
                return _cachedRates;

            try
            {
                var url = "https://www.cbr-xml-daily.ru/daily_json.js";
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);

                var valute = doc.RootElement.GetProperty("Valute");
                var rates = new Dictionary<string, decimal>();

                foreach (var prop in valute.EnumerateObject())
                {
                    var code = prop.Name;
                    var value = prop.Value.GetProperty("Value").GetDecimal();
                    var nominal = prop.Value.GetProperty("Nominal").GetDecimal();
                    rates[code] = value / nominal;
                }

                _cachedRates = rates;
                _cacheTime = DateTime.UtcNow;
                return rates;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CurrencyService] Ошибка запроса к ЦБ: {ex.Message}. Используем fallback-курсы.");
                return _fallbackRates;
            }
        }
    }
}