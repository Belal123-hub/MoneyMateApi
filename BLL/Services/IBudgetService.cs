using DTO.Budget;
using System.Threading.Tasks;

namespace BLL.Services
{
    public interface IBudgetService
    {
        Task<BudgetResponse> GetCurrentBudgetAsync(int userId);
        Task<BudgetResponse> UpdateBudgetAsync(int userId, BudgetUpdate request);
        Task RecordExpenseAsync(int userId, decimal amount);
        Task ReverseExpenseAsync(int userId, decimal amount);
    }
}