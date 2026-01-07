using DAL.Data;
using DTO.FinancialSummary;
using DTO.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BLL.Services
{
    public class FinancialSummaryService : IFinancialSummaryService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<FinancialSummaryService> _logger;
        private readonly ICurrencyService _currencyService;

        public FinancialSummaryService(
            ApplicationDbContext context,
            ILogger<FinancialSummaryService> logger,
            ICurrencyService currencyService)
        {
            _context = context;
            _logger = logger;
            _currencyService = currencyService;
        }

        public async Task<FinancialSummaryResponse> GetCurrentSummaryAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var month = now.Month;
            var year = now.Year;

            // Get user with default currency
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                throw new KeyNotFoundException("User not found");

            // Try to get existing summary
            var summary = await _context.FinancialSummaries
                .FirstOrDefaultAsync(fs => fs.UserId == userId &&
                                          fs.Month == month &&
                                          fs.Year == year &&
                                          fs.IsActive);

            // Create if missing
            if (summary == null)
            {
                summary = new FinancialSummary
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    TotalIncome = 0,
                    TotalSpent = 0,
                    TotalSaved = 0,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };

                _context.FinancialSummaries.Add(summary);
                await _context.SaveChangesAsync();
            }

            // Get user's default currency
            var displayCurrency = user.DefaultCurrency?.ToUpper() ?? "USD";

            // Convert totals to user's default currency
            var convertedIncome = await ConvertToUserCurrency(summary.TotalIncome, userId, displayCurrency);
            var convertedSpent = await ConvertToUserCurrency(summary.TotalSpent, userId, displayCurrency);
            var convertedSaved = await ConvertToUserCurrency(summary.TotalSaved, userId, displayCurrency);

            return new FinancialSummaryResponse
            {
                Month = summary.Month,
                Year = summary.Year,
                TotalIncome = convertedIncome.ToString("F2"),
                TotalSpent = convertedSpent.ToString("F2"),
                TotalSaved = convertedSaved.ToString("F2"),
                Id = summary.Id,
                CreatedAt = summary.CreateDateTime,
                Currency = displayCurrency
            };
        }

        public async Task UpdateMonthlySummaryAsync(int userId, decimal amount, TransactionType type, int walletId)
        {
            var now = DateTime.UtcNow;
            var month = now.Month;
            var year = now.Year;

            var summary = await _context.FinancialSummaries
                .FirstOrDefaultAsync(fs => fs.UserId == userId &&
                                          fs.Month == month &&
                                          fs.Year == year &&
                                          fs.IsActive);

            if (summary == null)
            {
                summary = new FinancialSummary
                {
                    UserId = userId,
                    Month = month,
                    Year = year,
                    TotalIncome = 0,
                    TotalSpent = 0,
                    TotalSaved = 0,
                    CreateDateTime = now,
                    ModifyDateTime = now,
                    IsActive = true
                };
                _context.FinancialSummaries.Add(summary);
            }

            // Get wallet and user for currency conversion
            var wallet = await _context.Wallets.FindAsync(walletId);
            var user = await _context.Users.FindAsync(userId);

            if (wallet == null || user == null)
                throw new KeyNotFoundException("Wallet or user not found");

            var displayCurrency = user.DefaultCurrency?.ToUpper() ?? "USD";
            var convertedAmount = await _currencyService.ConvertAmountAsync(amount, wallet.Currency, displayCurrency);

            if (type == TransactionType.INCOME)
            {
                summary.TotalIncome += convertedAmount;

                // Check if wallet is savings account - FIXED
                if (wallet.WalletType == WalletType.SAVINGS ||
                    wallet.Name.ToLower().Contains("savings"))
                {
                    summary.TotalSaved += convertedAmount;
                }
            }
            else if (type == TransactionType.EXPENSE)
            {
                summary.TotalSpent += convertedAmount;
            }

            summary.ModifyDateTime = now;
            await _context.SaveChangesAsync();
        }

        public async Task RecalculateMonthlySummaryAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var month = now.Month;
            var year = now.Year;

            var summary = await _context.FinancialSummaries
                .FirstOrDefaultAsync(fs => fs.UserId == userId &&
                                          fs.Month == month &&
                                          fs.Year == year &&
                                          fs.IsActive);

            if (summary == null)
                return;

            // Get all transactions for current month
            var transactions = await _context.Transactions
                .Include(t => t.Wallet)
                .Where(t => t.UserId == userId &&
                           t.TransactionDate.Month == month &&
                           t.TransactionDate.Year == year)
                .ToListAsync();

            var user = await _context.Users.FindAsync(userId);
            var displayCurrency = user?.DefaultCurrency?.ToUpper() ?? "USD";

            decimal totalIncome = 0;
            decimal totalSpent = 0;
            decimal totalSaved = 0;

            foreach (var transaction in transactions)
            {
                var convertedAmount = await _currencyService.ConvertAmountAsync(
                    transaction.Amount,
                    transaction.Wallet.Currency,
                    displayCurrency);

                if (transaction.Type == TransactionType.INCOME)
                {
                    totalIncome += convertedAmount;

                    // Check if wallet is savings - FIXED
                    if (transaction.Wallet.WalletType == WalletType.SAVINGS ||
                        transaction.Wallet.Name.ToLower().Contains("savings"))
                    {
                        totalSaved += convertedAmount;
                    }
                }
                else if (transaction.Type == TransactionType.EXPENSE)
                {
                    totalSpent += convertedAmount;
                }
            }

            summary.TotalIncome = totalIncome;
            summary.TotalSpent = totalSpent;
            summary.TotalSaved = totalSaved;
            summary.ModifyDateTime = now;

            await _context.SaveChangesAsync();
        }

        private async Task<decimal> ConvertToUserCurrency(decimal amount, int userId, string targetCurrency)
        {
            // Get user's wallets to determine base currency
            var wallets = await _context.Wallets
                .Where(w => w.UserId == userId)
                .ToListAsync();

            if (!wallets.Any())
                return amount;

            var baseCurrency = wallets.First().Currency;

            if (baseCurrency.ToUpper() == targetCurrency.ToUpper())
                return amount;

            return await _currencyService.ConvertAmountAsync(amount, baseCurrency, targetCurrency);
        }
    }
}