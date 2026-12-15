using System.Text.Json;

namespace RateCheckAPI.Services
{
    public class CurrencyService
    {
        private readonly HttpClient _httpClient;
        private Dictionary<string, decimal> _cachedRates = new();
        private DateTime _cacheTime = DateTime.MinValue;
        private readonly TimeSpan _cacheTtl = TimeSpan.FromHours(1);

        // Fallback-курсы, если ЦБ недоступен (чтобы API не падал)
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
            // 1. Если кэш свежий — возвращаем его
            if (_cachedRates.Count > 0 && DateTime.UtcNow - _cacheTime < _cacheTtl)
                return _cachedRates;

            try
            {
                // 2. Запрос к ЦБ РФ (JSON-зеркало)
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
                    // Курс за 1 единицу валюты
                    rates[code] = value / nominal;
                }

                _cachedRates = rates;
                _cacheTime = DateTime.UtcNow;
                return rates;
            }
            catch (Exception ex)
            {
                // 3. Если ЦБ недоступен — возвращаем fallback
                Console.WriteLine($"[CurrencyService] Ошибка запроса к ЦБ: {ex.Message}. Используем fallback-курсы.");
                return _fallbackRates;
            }
        }
    }
}