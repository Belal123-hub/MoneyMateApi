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

            // Calculate current_saved from transactions (LIVE calculation)
            var calculatedCurrentSaved = await ComputeSavingsWalletNetForMonthAsync(userId, year, month);

            // Try to get existing savings goal for current month
            var goal = await _context.MonthlySavingsGoals
                .FirstOrDefaultAsync(g => g.UserId == userId &&
                                         g.Month == month &&
                                         g.Year == year &&
                                         g.IsActive);

            // If no goal exists, create one with calculated value
            if (goal == null)
            {
                goal = new MonthlySavingsGoal
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    TargetAmount = 0.00m,
                    CurrentSaved = calculatedCurrentSaved,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };

                _context.MonthlySavingsGoals.Add(goal);
                await _context.SaveChangesAsync();
            }
            else
            {
                // UPDATE the stored CurrentSaved to match transactions
                goal.CurrentSaved = calculatedCurrentSaved;
                goal.ModifyDateTime = now;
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

            // Calculate current_saved from transactions
            var calculatedCurrentSaved = await ComputeSavingsWalletNetForMonthAsync(userId, year, month);

            var goal = await _context.MonthlySavingsGoals
                .FirstOrDefaultAsync(g => g.UserId == userId &&
                                         g.Month == month &&
                                         g.Year == year &&
                                         g.IsActive);

            if (goal == null)
            {
                goal = new MonthlySavingsGoal
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    TargetAmount = targetAmount,
                    CurrentSaved = calculatedCurrentSaved,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };

                _context.MonthlySavingsGoals.Add(goal);
            }
            else
            {
                goal.TargetAmount = targetAmount;
                goal.CurrentSaved = calculatedCurrentSaved;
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

            // Recalculate from transactions instead of just adding
            var calculatedCurrentSaved = await ComputeSavingsWalletNetForMonthAsync(userId, year, month);

            var goal = await _context.MonthlySavingsGoals
                .FirstOrDefaultAsync(g => g.UserId == userId &&
                                         g.Month == month &&
                                         g.Year == year &&
                                         g.IsActive);

            if (goal == null)
            {
                goal = new MonthlySavingsGoal
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    TargetAmount = 0.00m,
                    CurrentSaved = calculatedCurrentSaved,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };

                _context.MonthlySavingsGoals.Add(goal);
            }
            else
            {
                goal.CurrentSaved = calculatedCurrentSaved;
                goal.ModifyDateTime = now;
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation($"Recorded savings for user {userId}. Total saved from transactions: {calculatedCurrentSaved}");
        }

        /// <summary>
        /// Recalculates savings goal for a specific user/month based on transaction history
        /// </summary>
        public async Task RecalculateSavingsGoalForUserMonthAsync(int userId, int year, int month)
        {
            var net = await ComputeSavingsWalletNetForMonthAsync(userId, year, month);
            var now = DateTime.UtcNow;

            var goal = await _context.MonthlySavingsGoals
                .FirstOrDefaultAsync(g => g.UserId == userId &&
                                          g.Month == month &&
                                          g.Year == year &&
                                          g.IsActive);

            if (goal == null)
            {
                _context.MonthlySavingsGoals.Add(new MonthlySavingsGoal
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    TargetAmount = 0.00m,
                    CurrentSaved = net,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                });
            }
            else
            {
                goal.CurrentSaved = net;
                goal.ModifyDateTime = now;
            }

            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// Net = sum(INCOME) − sum(EXPENSE) for active, non-deleted transactions in [month start, next month)
        /// whose wallet belongs to the user and has wallet type "savings" (case-insensitive). TRANSFER excluded.
        /// </summary>
        private async Task<decimal> ComputeSavingsWalletNetForMonthAsync(int userId, int year, int month)
        {
            var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = start.AddMonths(1);

            var savingsWalletIds = await _context.Wallets
                .AsNoTracking()
                .Where(w => w.UserId == userId && w.WalletTypeString.ToLower() == "savings")
                .Select(w => w.Id)
                .ToListAsync();

            if (savingsWalletIds.Count == 0)
                return 0m;

            var baseQuery = _context.Transactions
                .AsNoTracking()
                .Where(t => t.UserId == userId
                            && t.IsActive
                            && t.DeleteDateTime == null
                            && savingsWalletIds.Contains(t.WalletId)
                            && t.TransactionDate >= start
                            && t.TransactionDate < end
                            && (t.Type == TransactionType.INCOME || t.Type == TransactionType.EXPENSE));

            var income = await baseQuery.Where(t => t.Type == TransactionType.INCOME).SumAsync(t => (decimal?)t.Amount) ?? 0m;
            var expense = await baseQuery.Where(t => t.Type == TransactionType.EXPENSE).SumAsync(t => (decimal?)t.Amount) ?? 0m;

            _logger.LogDebug($"ComputeSavingsWalletNetForMonthAsync: User {userId}, Month {year}-{month}, Income={income}, Expense={expense}, Net={income - expense}");

            return income - expense;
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