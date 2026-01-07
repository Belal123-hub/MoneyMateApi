using DAL.Data;
using DTO.Category;
using DTO.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BLL.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CategoryService> _logger;

        public CategoryService(
            ApplicationDbContext context,
            ILogger<CategoryService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<CategoryResponse>> GetUserCategoriesAsync(int userId)
        {
            var categories = await _context.Categories
                .Where(c => c.IsActive &&
                           (c.UserId == null || c.UserId == userId))
                .OrderBy(c => c.UserId.HasValue) // System categories first
                .ThenBy(c => c.Name)
                .ToListAsync();

            return categories.Select(MapToCategoryResponse).ToList();
        }

        public async Task<List<CategoryResponse>> GetCategoriesByTypeAsync(int userId, TransactionType type)
        {
            var categories = await _context.Categories
                .Where(c => c.IsActive &&
                           c.Type == type &&
                           (c.UserId == null || c.UserId == userId))
                .OrderBy(c => c.UserId.HasValue)
                .ThenBy(c => c.Name)
                .ToListAsync();

            return categories.Select(MapToCategoryResponse).ToList();
        }

        public async Task<CategoryResponse> GetCategoryAsync(int userId, int categoryId)
        {
            var category = await _context.Categories
                .Include(c => c.Transactions)
                .FirstOrDefaultAsync(c => c.Id == categoryId &&
                                         c.IsActive &&
                                         (c.UserId == null || c.UserId == userId));

            if (category == null)
                throw new KeyNotFoundException("Category not found or you don't have permission");

            return MapToCategoryResponse(category);
        }

        public async Task<CategoryResponse> CreateCategoryAsync(int userId, CategoryCreate request)
        {
            // Check if user already has a category with same name
            var existingCategory = await _context.Categories
                .FirstOrDefaultAsync(c => c.Name.ToLower() == request.Name.ToLower() &&
                                         c.UserId == userId &&
                                         c.IsActive);

            if (existingCategory != null)
                throw new ArgumentException($"Category '{request.Name}' already exists");

            // Users can only create INCOME or EXPENSE categories (no TRANSFER)
            if (request.Type == TransactionType.TRANSFER)
                throw new ArgumentException("Cannot create TRANSFER categories. These are system-only.");

            var category = new Category
            {
                Name = request.Name,
                Type = request.Type, // Direct assignment - no conversion needed!
                Color = request.Color ?? "#000000",
                Icon = request.Icon,
                UserId = userId,
                CreateDateTime = DateTime.UtcNow,
                ModifyDateTime = DateTime.UtcNow,
                IsActive = true
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return MapToCategoryResponse(category);
        }

        public async Task<CategoryResponse> UpdateCategoryAsync(int userId, int categoryId, CategoryUpdate request)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == categoryId && c.IsActive);

            if (category == null)
                throw new KeyNotFoundException("Category not found");

            // Check permissions: user can only update their own categories
            if (category.UserId != userId)
                throw new UnauthorizedAccessException("Cannot update system or other user's categories");

            // Check name uniqueness if name is being updated
            if (!string.IsNullOrEmpty(request.Name) && request.Name != category.Name)
            {
                var existingCategory = await _context.Categories
                    .FirstOrDefaultAsync(c => c.Name.ToLower() == request.Name.ToLower() &&
                                             c.UserId == userId &&
                                             c.Id != categoryId &&
                                             c.IsActive);

                if (existingCategory != null)
                    throw new ArgumentException($"Category '{request.Name}' already exists");
            }

            // Update fields if provided
            if (!string.IsNullOrEmpty(request.Name))
                category.Name = request.Name;

            if (!string.IsNullOrEmpty(request.Color))
                category.Color = request.Color;

            if (request.Icon != null)
                category.Icon = request.Icon;

            category.ModifyDateTime = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // Reload with transactions for count
            await _context.Entry(category).Collection(c => c.Transactions).LoadAsync();
            return MapToCategoryResponse(category);
        }

        public async Task DeleteCategoryAsync(int userId, int categoryId)
        {
            var category = await _context.Categories
                .Include(c => c.Transactions)
                .FirstOrDefaultAsync(c => c.Id == categoryId && c.IsActive);

            if (category == null)
                throw new KeyNotFoundException("Category not found");

            // Check permissions: user can only delete their own categories
            if (category.UserId != userId)
                throw new UnauthorizedAccessException("Cannot delete system or other user's categories");

            // Check if category has transactions
            if (category.Transactions.Any())
                throw new InvalidOperationException("Cannot delete category with existing transactions. Consider updating transactions to use a different category first.");

            // Soft delete
            category.IsActive = false;
            category.DeleteDateTime = DateTime.UtcNow;
            category.ModifyDateTime = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }

        private CategoryResponse MapToCategoryResponse(Category category)
        {
            return new CategoryResponse
            {
                Id = category.Id,
                Name = category.Name,
                Type = category.Type,
                Color = category.Color,
                Icon = category.Icon,
                UserId = category.UserId
            };
        }
    }
}