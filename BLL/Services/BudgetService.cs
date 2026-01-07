using DAL.Data;
using DTO.Budget;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BLL.Services
{
    public class BudgetService : IBudgetService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BudgetService> _logger;

        public BudgetService(
            ApplicationDbContext context,
            ILogger<BudgetService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<BudgetResponse> GetCurrentBudgetAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var today = now.Date;
            var month = now.Month;
            var year = now.Year;

            // Try to get existing budget for current month
            var budget = await _context.Budgets
                .FirstOrDefaultAsync(b => b.UserId == userId &&
                                         b.Month == month &&
                                         b.Year == year &&
                                         b.IsActive);

            // If no budget exists, create one with default values
            if (budget == null)
            {
                budget = new Budget
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    MonthlyLimit = "0.00",
                    DailyLimit = "0.00",
                    MonthlySpent = "0.00",
                    DailySpent = "0.00",
                    LastUpdatedDate = today,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };

                _context.Budgets.Add(budget);
                await _context.SaveChangesAsync();
            }
            else
            {
                // Check if we need to reset daily spending (new day)
                if (budget.LastUpdatedDate.Date < today)
                {
                    budget.DailySpent = "0.00";
                    budget.LastUpdatedDate = today;
                    budget.ModifyDateTime = now;
                    await _context.SaveChangesAsync();
                }
            }

            return MapToBudgetResponse(budget);
        }

        public async Task<BudgetResponse> UpdateBudgetAsync(int userId, BudgetUpdate request)
        {
            if (request.MonthlyLimit == null && request.DailyLimit == null)
                throw new ArgumentException("At least one limit must be provided");

            var now = DateTime.UtcNow;
            var today = now.Date;
            var month = now.Month;
            var year = now.Year;

            var budget = await _context.Budgets
                .FirstOrDefaultAsync(b => b.UserId == userId &&
                                         b.Month == month &&
                                         b.Year == year &&
                                         b.IsActive);

            // If no budget exists, create one
            if (budget == null)
            {
                budget = new Budget
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    MonthlyLimit = request.MonthlyLimit,
                    DailyLimit = request.DailyLimit,
                    MonthlySpent = "0.00",
                    DailySpent = "0.00",
                    LastUpdatedDate = today,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };

                _context.Budgets.Add(budget);
            }
            else
            {
                // Update existing budget
                budget.MonthlyLimit = request.MonthlyLimit;
                budget.DailyLimit = request.DailyLimit;
                budget.ModifyDateTime = now;

                // Check if we need to reset daily spending (new day)
                if (budget.LastUpdatedDate.Date < today)
                {
                    budget.DailySpent = "0.00";
                    budget.LastUpdatedDate = today;
                }
            }

            await _context.SaveChangesAsync();
            return MapToBudgetResponse(budget);
        }

        public async Task RecordExpenseAsync(int userId, decimal amount)
        {
            if (amount <= 0)
                return;

            var now = DateTime.UtcNow;
            var today = now.Date;
            var month = now.Month;
            var year = now.Year;

            var budget = await _context.Budgets
                .FirstOrDefaultAsync(b => b.UserId == userId &&
                                         b.Month == month &&
                                         b.Year == year &&
                                         b.IsActive);

            // If no budget exists, create one with default values
            if (budget == null)
            {
                budget = new Budget
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    MonthlyLimit = "0.00",
                    DailyLimit = "0.00",
                    MonthlySpent = amount.ToString("F2"),
                    DailySpent = amount.ToString("F2"),
                    LastUpdatedDate = today,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };

                _context.Budgets.Add(budget);
            }
            else
            {
                // Check if we need to reset daily spending (new day)
                if (budget.LastUpdatedDate.Date < today)
                {
                    budget.DailySpent = "0.00";
                    budget.LastUpdatedDate = today;
                }

                // Update spending
                var currentMonthly = budget.GetMonthlySpentDecimal();
                var currentDaily = budget.GetDailySpentDecimal();

                budget.SetMonthlySpentDecimal(currentMonthly + amount);
                budget.SetDailySpentDecimal(currentDaily + amount);
                budget.ModifyDateTime = now;
            }

            await _context.SaveChangesAsync();
        }

        public async Task ReverseExpenseAsync(int userId, decimal amount)
        {
            if (amount <= 0)
                return;

            var now = DateTime.UtcNow;
            var today = now.Date;
            var month = now.Month;
            var year = now.Year;

            var budget = await _context.Budgets
                .FirstOrDefaultAsync(b => b.UserId == userId &&
                                         b.Month == month &&
                                         b.Year == year &&
                                         b.IsActive);

            if (budget == null)
            {
                _logger.LogWarning($"No budget found for user {userId} when reversing expense");
                return;
            }

            // Check if we need to reset daily spending (new day) before reversing
            if (budget.LastUpdatedDate.Date < today)
            {
                budget.DailySpent = "0.00";
                budget.LastUpdatedDate = today;
            }

            // Reverse the expense
            var currentMonthly = budget.GetMonthlySpentDecimal();
            var currentDaily = budget.GetDailySpentDecimal();

            var newMonthly = Math.Max(0, currentMonthly - amount);
            var newDaily = Math.Max(0, currentDaily - amount);

            budget.SetMonthlySpentDecimal(newMonthly);
            budget.SetDailySpentDecimal(newDaily);
            budget.ModifyDateTime = now;

            await _context.SaveChangesAsync();
        }

        private BudgetResponse MapToBudgetResponse(Budget budget)
        {
            return new BudgetResponse
            {
                Id = budget.Id,
                MonthlyLimit = budget.MonthlyLimit,
                DailyLimit = budget.DailyLimit,
                MonthlySpent = budget.MonthlySpent,
                DailySpent = budget.DailySpent,
                Month = budget.Month,
                Year = budget.Year,
                LastUpdatedDate = budget.LastUpdatedDate.ToString("yyyy-MM-dd"),
                CreatedAt = budget.CreateDateTime
            };
        }
    }
}