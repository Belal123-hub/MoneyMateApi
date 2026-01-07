using System.Threading.Tasks;

namespace BLL.Services
{
    public interface ICurrencyService
    {
        Task<decimal> ConvertAmountAsync(decimal amount, string fromCurrency, string toCurrency);
        decimal GetExchangeRate(string fromCurrency, string toCurrency);
    }
}