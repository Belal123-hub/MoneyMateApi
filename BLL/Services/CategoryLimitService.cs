using DAL.Data;
using DTO.CategoryLimit;
using DTO.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BLL.Services
{
    public class CategoryLimitService : ICategoryLimitService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CategoryLimitService> _logger;

        public CategoryLimitService(
            ApplicationDbContext context,
            ILogger<CategoryLimitService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<CategoryLimitResponse> SetLimitAsync(int userId, int categoryId, string monthlyLimit)
        {
            // Validate the monthly limit string
            if (!IsValidDecimalString(monthlyLimit))
                throw new ArgumentException("Invalid monthly limit format");

            // Parse to decimal for storage
            if (!decimal.TryParse(monthlyLimit, out var limitValue))
                throw new ArgumentException("Invalid monthly limit value");

            if (limitValue < 0)
                throw new ArgumentException("Monthly limit cannot be negative");

            // Verify category exists and user has access
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == categoryId &&
                                         c.IsActive &&
                                         (c.UserId == null || c.UserId == userId));

            if (category == null)
                throw new KeyNotFoundException("Category not found or you don't have permission");

            // Only allow limits for expense categories
            if (category.Type != TransactionType.EXPENSE)
                throw new ArgumentException("Can only set limits for expense categories");

            var limit = await _context.CategoryLimits
                .FirstOrDefaultAsync(cl => cl.UserId == userId &&
                                          cl.CategoryId == categoryId &&
                                          cl.IsActive);

            var now = DateTime.UtcNow;

            if (limit == null)
            {
                limit = new CategoryLimit
                {
                    UserId = userId,
                    CategoryId = categoryId,
                    MonthlyLimit = limitValue,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };

                _context.CategoryLimits.Add(limit);
            }
            else
            {
                limit.MonthlyLimit = limitValue;
                limit.ModifyDateTime = now;
            }

            await _context.SaveChangesAsync();

            return MapToCategoryLimitResponse(limit);
        }

        public async Task<List<CategoryLimitOverviewItem>> GetAllCategoryLimitsWithSpentAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var currentMonth = now.Month;
            var currentYear = now.Year;

            // Get all expense categories for user
            var categories = await _context.Categories
                .Where(c => c.IsActive &&
                           c.Type == TransactionType.EXPENSE &&
                           (c.UserId == null || c.UserId == userId))
                .ToListAsync();

            var results = new List<CategoryLimitOverviewItem>();

            foreach (var category in categories)
            {
                // Calculate total spent in this category for current month
                var monthlySpent = await _context.Transactions
                    .Where(t => t.UserId == userId &&
                               t.CategoryId == category.Id &&
                               t.Type == TransactionType.EXPENSE &&
                               t.TransactionDate.Month == currentMonth &&
                               t.TransactionDate.Year == currentYear &&
                               t.IsActive)
                    .SumAsync(t => (decimal?)t.Amount) ?? 0;

                // Get limit if exists
                var limit = await _context.CategoryLimits
                    .FirstOrDefaultAsync(cl => cl.UserId == userId &&
                                              cl.CategoryId == category.Id &&
                                              cl.IsActive);

                results.Add(new CategoryLimitOverviewItem
                {
                    CategoryId = category.Id,
                    CategoryName = category.Name,
                    CategoryColor = category.Color,
                    CategoryIcon = category.Icon,
                    MonthlyLimit = (limit?.MonthlyLimit ?? 0).ToString("F2"),
                    MonthlySpent = monthlySpent.ToString("F2")
                });
            }

            return results;
        }

        private CategoryLimitResponse MapToCategoryLimitResponse(CategoryLimit limit)
        {
            return new CategoryLimitResponse
            {
                Id = limit.Id,
                CategoryId = limit.CategoryId,
                UserId = limit.UserId,
                MonthlyLimit = limit.MonthlyLimit.ToString("F2")
            };
        }

        private bool IsValidDecimalString(string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;

            var regex = new Regex(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$");
            if (!regex.IsMatch(value))
                return false;

            return decimal.TryParse(value, out _);
        }
        public async Task DeleteLimitAsync(int userId, int categoryId)
        {
            var limit = await _context.CategoryLimits
                .FirstOrDefaultAsync(cl => cl.UserId == userId &&
                                          cl.CategoryId == categoryId &&
                                          cl.IsActive);

            if (limit == null)
                throw new KeyNotFoundException("Category limit not found");

            // Soft delete
            limit.IsActive = false;
            limit.DeleteDateTime = DateTime.UtcNow;
            limit.ModifyDateTime = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }
    }
}