using DTO.SavingsGoal;
using System.Threading.Tasks;

namespace BLL.Services
{
    public interface ISavingsGoalService
    {
        Task<SavingsGoalResponse> GetCurrentSavingsGoalAsync(int userId);
        Task<SavingsGoalResponse> UpdateSavingsTargetAsync(int userId, decimal targetAmount);
        Task RecordSavingsAsync(int userId, decimal amount, int walletId);
        Task RecalculateSavingsGoalForUserMonthAsync(int userId, int year, int month);
    }
}