using DAL.Data;
using DTO.Enums;
using DTO.SavingsGoal;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace BLL.Services
{
    public class SavingsGoalService : ISavingsGoalService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<SavingsGoalService> _logger;

        public SavingsGoalService(
            ApplicationDbContext context,
            ILogger<SavingsGoalService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<SavingsGoalResponse> GetCurrentSavingsGoalAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var month = now.Month;
            var year = now.Year;

            // Try to get existing savings goal for current month
            var goal = await _context.MonthlySavingsGoals
                .FirstOrDefaultAsync(g => g.UserId == userId &&
                                         g.Month == month &&
                                         g.Year == year &&
                                         g.IsActive);

            // If no goal exists, create one with default values
            if (goal == null)
            {
                goal = new MonthlySavingsGoal
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    TargetAmount = 0.00m,
                    CurrentSaved = 0.00m,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };

                _context.MonthlySavingsGoals.Add(goal);
                await _context.SaveChangesAsync();
            }

            return MapToSavingsGoalResponse(goal);
        }

        public async Task<SavingsGoalResponse> UpdateSavingsTargetAsync(int userId, decimal targetAmount)
        {
            if (targetAmount < 0)
                throw new ArgumentException("Target amount cannot be negative");

            var now = DateTime.UtcNow;
            var month = now.Month;
            var year = now.Year;

            var goal = await _context.MonthlySavingsGoals
                .FirstOrDefaultAsync(g => g.UserId == userId &&
                                         g.Month == month &&
                                         g.Year == year &&
                                         g.IsActive);

            // If no goal exists, create one
            if (goal == null)
            {
                goal = new MonthlySavingsGoal
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    TargetAmount = targetAmount,
                    CurrentSaved = 0.00m,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };

                _context.MonthlySavingsGoals.Add(goal);
            }
            else
            {
                // Update existing goal
                goal.TargetAmount = targetAmount;
                goal.ModifyDateTime = now;
            }

            await _context.SaveChangesAsync();
            return MapToSavingsGoalResponse(goal);
        }

        public async Task RecordSavingsAsync(int userId, decimal amount, int walletId)
        {
            if (amount <= 0)
                return;

            // Get the wallet to check if it's a savings type
            var wallet = await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == walletId && w.UserId == userId);

            if (wallet == null)
            {
                _logger.LogWarning($"Wallet {walletId} not found for user {userId}");
                return;
            }

            // Only record savings for SAVINGS wallet type
            if (wallet.WalletType != WalletType.SAVINGS)
            {
                _logger.LogDebug($"Wallet {walletId} is not a savings wallet. Type: {wallet.WalletType}");
                return;
            }

            var now = DateTime.UtcNow;
            var month = now.Month;
            var year = now.Year;

            var goal = await _context.MonthlySavingsGoals
                .FirstOrDefaultAsync(g => g.UserId == userId &&
                                         g.Month == month &&
                                         g.Year == year &&
                                         g.IsActive);

            // If no goal exists, create one
            if (goal == null)
            {
                goal = new MonthlySavingsGoal
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    TargetAmount = 0.00m,
                    CurrentSaved = amount,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };

                _context.MonthlySavingsGoals.Add(goal);
            }
            else
            {
                // Update current saved amount
                goal.CurrentSaved += amount;
                goal.ModifyDateTime = now;
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation($"Recorded savings of {amount} for user {userId}. Total saved: {goal.CurrentSaved}");
        }

        private SavingsGoalResponse MapToSavingsGoalResponse(MonthlySavingsGoal goal)
        {
            return new SavingsGoalResponse
            {
                Id = goal.Id,
                Month = goal.Month,
                Year = goal.Year,
                TargetAmount = goal.TargetAmount,
                CurrentSaved = goal.CurrentSaved
            };
        }
    }
}
