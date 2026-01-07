using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BLL.Services
{
    public class CurrencyService : ICurrencyService
    {
        private readonly ILogger<CurrencyService> _logger;
        private readonly Dictionary<string, decimal> _exchangeRates;

        public CurrencyService(ILogger<CurrencyService> logger)
        {
            _logger = logger;

            // Simple hardcoded exchange rates for demo
            // In production, use an API like https://exchangerate.host/
            _exchangeRates = new Dictionary<string, decimal>
            {
                { "USD_USD", 1.0m },
                { "USD_EUR", 0.85m },
                { "USD_GBP", 0.73m },
                { "USD_JPY", 110.0m },
                { "USD_CAD", 1.25m },
                { "USD_AUD", 1.35m },
                { "EUR_USD", 1.18m },
                { "GBP_USD", 1.37m },
                { "JPY_USD", 0.0091m },
                { "CAD_USD", 0.80m },
                { "AUD_USD", 0.74m }
            };
        }

        public async Task<decimal> ConvertAmountAsync(decimal amount, string fromCurrency, string toCurrency)
        {
            try
            {
                // If same currency, no conversion needed
                if (fromCurrency.ToUpper() == toCurrency.ToUpper())
                    return amount;

                // Get exchange rate
                var rate = GetExchangeRate(fromCurrency, toCurrency);

                // Convert amount
                var convertedAmount = amount * rate;

                _logger.LogDebug($"Converted {amount} {fromCurrency} to {convertedAmount:F2} {toCurrency} at rate {rate}");

                return convertedAmount;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error converting {amount} from {fromCurrency} to {toCurrency}");
                return amount; // Fallback to original amount
            }
        }

        public decimal GetExchangeRate(string fromCurrency, string toCurrency)
        {
            var from = fromCurrency.ToUpper();
            var to = toCurrency.ToUpper();
            var key = $"{from}_{to}";

            // Check if we have direct rate
            if (_exchangeRates.TryGetValue(key, out var rate))
                return rate;

            // Check if we have reverse rate
            var reverseKey = $"{to}_{from}";
            if (_exchangeRates.TryGetValue(reverseKey, out var reverseRate))
                return 1 / reverseRate;

            // Try to convert through USD if possible
            if (from != "USD" && to != "USD")
            {
                var fromToUsdKey = $"{from}_USD";
                var usdToToKey = $"USD_{to}";

                if (_exchangeRates.TryGetValue(fromToUsdKey, out var fromToUsd) &&
                    _exchangeRates.TryGetValue(usdToToKey, out var usdToTo))
                {
                    return fromToUsd * usdToTo;
                }
            }

            // Default to 1:1 if no rate found
            _logger.LogWarning($"No exchange rate found for {fromCurrency} to {toCurrency}. Using 1:1.");
            return 1.0m;
        }
    }
}