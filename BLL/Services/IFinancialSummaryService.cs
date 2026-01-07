using DTO.FinancialSummary;
using System.Threading.Tasks;

namespace BLL.Services
{
    public interface IFinancialSummaryService
    {
        Task<FinancialSummaryResponse> GetCurrentSummaryAsync(int userId);
        Task UpdateMonthlySummaryAsync(int userId, decimal amount, DTO.Enums.TransactionType type, int walletId);
        Task RecalculateMonthlySummaryAsync(int userId);
    }
}