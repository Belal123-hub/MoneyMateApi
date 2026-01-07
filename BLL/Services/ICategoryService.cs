using DTO.Category;
using DTO.Enums;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BLL.Services
{
    public interface ICategoryService
    {
        Task<List<CategoryResponse>> GetUserCategoriesAsync(int userId);
        Task<List<CategoryResponse>> GetCategoriesByTypeAsync(int userId, TransactionType type); // Back to TransactionType
        Task<CategoryResponse> GetCategoryAsync(int userId, int categoryId);
        Task<CategoryResponse> CreateCategoryAsync(int userId, CategoryCreate request);
        Task<CategoryResponse> UpdateCategoryAsync(int userId, int categoryId, CategoryUpdate request);
        Task DeleteCategoryAsync(int userId, int categoryId);
    }
}