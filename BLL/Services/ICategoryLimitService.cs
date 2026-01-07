using DTO.CategoryLimit;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BLL.Services
{
    public interface ICategoryLimitService
    {
        Task<CategoryLimitResponse> SetLimitAsync(int userId, int categoryId, string monthlyLimit);
        Task DeleteLimitAsync(int userId, int categoryId);
        Task<List<CategoryLimitOverviewItem>> GetAllCategoryLimitsWithSpentAsync(int userId);
    }
}