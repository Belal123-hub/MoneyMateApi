using DAL.Data;
using DTO.Analytics;
using DTO.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BLL.Services
{
    public class AnalyticsService : IAnalyticsService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AnalyticsService> _logger;
        private readonly ICurrencyService _currencyService;

        public AnalyticsService(
            ApplicationDbContext context,
            ILogger<AnalyticsService> logger,
            ICurrencyService currencyService)
        {
            _context = context;
            _logger = logger;
            _currencyService = currencyService;
        }

        public async Task<PeriodSummary> GetCategorySummaryAsync(int userId, DateTime startDate, DateTime endDate)
        {
            try
            {
                // Validate date range
                if (startDate > endDate)
                    throw new ArgumentException("Start date cannot be after end date");

                // Limit range to 1 year maximum
                if ((endDate - startDate).Days > 365)
                    throw new ArgumentException("Date range cannot exceed 1 year");

                // Get user for currency conversion
                var user = await _context.Users.FindAsync(userId);
                var displayCurrency = user?.DefaultCurrency?.ToUpper() ?? "USD";

                // Query expenses by category
                var expenseResults = await _context.Transactions
                    .Where(t => t.UserId == userId &&
                               t.IsActive &&
                               t.Type == TransactionType.EXPENSE &&
                               t.TransactionDate.Date >= startDate.Date &&
                               t.TransactionDate.Date <= endDate.Date)
                    .GroupBy(t => new { t.CategoryId, CategoryName = t.Category.Name, CategoryType = t.Category.Type })
                    .Select(g => new
                    {
                        CategoryId = g.Key.CategoryId,
                        CategoryName = g.Key.CategoryName,
                        CategoryType = g.Key.CategoryType,
                        TotalAmount = g.Sum(t => t.Amount),
                        TransactionCount = g.Count()
                    })
                    .ToListAsync();

                // Query incomes by category
                var incomeResults = await _context.Transactions
                    .Where(t => t.UserId == userId &&
                               t.IsActive &&
                               t.Type == TransactionType.INCOME &&
                               t.TransactionDate.Date >= startDate.Date &&
                               t.TransactionDate.Date <= endDate.Date)
                    .GroupBy(t => new { t.CategoryId, CategoryName = t.Category.Name, CategoryType = t.Category.Type })
                    .Select(g => new
                    {
                        CategoryId = g.Key.CategoryId,
                        CategoryName = g.Key.CategoryName,
                        CategoryType = g.Key.CategoryType,
                        TotalAmount = g.Sum(t => t.Amount),
                        TransactionCount = g.Count()
                    })
                    .ToListAsync();

                // Convert amounts to user's currency and calculate totals
                decimal totalExpenses = 0;
                decimal totalIncomes = 0;

                var expenseSummaries = new List<CategorySummary>();
                foreach (var result in expenseResults)
                {
                    var convertedAmount = await ConvertTransactionAmount(result.TotalAmount, userId, displayCurrency);
                    totalExpenses += convertedAmount;

                    expenseSummaries.Add(new CategorySummary
                    {
                        CategoryId = result.CategoryId,
                        CategoryName = result.CategoryName,
                        CategoryType = result.CategoryType.ToString().ToLowerInvariant(),
                        TotalAmount = convertedAmount,
                        TransactionCount = result.TransactionCount
                    });
                }

                var incomeSummaries = new List<CategorySummary>();
                foreach (var result in incomeResults)
                {
                    var convertedAmount = await ConvertTransactionAmount(result.TotalAmount, userId, displayCurrency);
                    totalIncomes += convertedAmount;

                    incomeSummaries.Add(new CategorySummary
                    {
                        CategoryId = result.CategoryId,
                        CategoryName = result.CategoryName,
                        CategoryType = result.CategoryType.ToString().ToLowerInvariant(),
                        TotalAmount = convertedAmount,
                        TransactionCount = result.TransactionCount
                    });
                }

                return new PeriodSummary
                {
                    Expenses = expenseSummaries,
                    Incomes = incomeSummaries,
                    TotalExpenses = totalExpenses,
                    TotalIncomes = totalIncomes,
                    NetFlow = totalIncomes - totalExpenses
                };
            }
            catch (ArgumentException ex)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating category summary");
                throw new Exception("Internal server error while generating category summary", ex);
            }
        }

        public async Task<List<MonthlyComparison>> GetMonthlyComparisonAsync(int userId, string month)
        {
            try
            {
                // Validate and parse selected month
                if (!DateTime.TryParseExact(month + "-01", "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out DateTime selectedDate))
                {
                    throw new ArgumentException("Invalid date format. Use YYYY-MM format (e.g., 2024-01)");
                }

                // Calculate previous month
                DateTime previousDate;
                if (selectedDate.Month == 1)
                {
                    previousDate = new DateTime(selectedDate.Year - 1, 12, 1);
                }
                else
                {
                    previousDate = new DateTime(selectedDate.Year, selectedDate.Month - 1, 1);
                }

                // Get date ranges for both months
                var (selectedStart, selectedEnd) = GetMonthRange(selectedDate);
                var (previousStart, previousEnd) = GetMonthRange(previousDate);

                // Get user for currency conversion
                var user = await _context.Users.FindAsync(userId);
                var displayCurrency = user?.DefaultCurrency?.ToUpper() ?? "USD";

                // Get selected month data
                var selectedMonthData = await _context.Transactions
                    .Include(t => t.Category)
                    .Where(t => t.UserId == userId &&
                               t.IsActive &&
                               t.TransactionDate.Date >= selectedStart &&
                               t.TransactionDate.Date <= selectedEnd)
                    .GroupBy(t => new { t.CategoryId, t.Category.Name, t.Type })
                    .Select(g => new
                    {
                        CategoryId = g.Key.CategoryId,
                        CategoryName = g.Key.Name,
                        TransactionType = g.Key.Type,
                        TotalAmount = g.Sum(t => t.Amount)
                    })
                    .ToListAsync();

                // Get previous month data
                var previousMonthData = await _context.Transactions
                    .Include(t => t.Category)
                    .Where(t => t.UserId == userId &&
                               t.IsActive &&
                               t.TransactionDate.Date >= previousStart &&
                               t.TransactionDate.Date <= previousEnd)
                    .GroupBy(t => new { t.CategoryId, t.Category.Name, t.Type })
                    .Select(g => new
                    {
                        CategoryId = g.Key.CategoryId,
                        CategoryName = g.Key.Name,
                        TransactionType = g.Key.Type,
                        TotalAmount = g.Sum(t => t.Amount)
                    })
                    .ToListAsync();

                // Create dictionaries for lookup
                var selectedDict = new Dictionary<(int, TransactionType), (string, decimal)>();
                foreach (var result in selectedMonthData)
                {
                    var convertedAmount = await ConvertTransactionAmount(result.TotalAmount, userId, displayCurrency);
                    selectedDict[(result.CategoryId, result.TransactionType)] =
                        (result.CategoryName, convertedAmount);
                }

                var previousDict = new Dictionary<(int, TransactionType), (string, decimal)>();
                foreach (var result in previousMonthData)
                {
                    var convertedAmount = await ConvertTransactionAmount(result.TotalAmount, userId, displayCurrency);
                    previousDict[(result.CategoryId, result.TransactionType)] =
                        (result.CategoryName, convertedAmount);
                }

                // Combine all categories from both months
                var allCategoryKeys = new HashSet<(int, TransactionType)>();
                foreach (var key in selectedDict.Keys) allCategoryKeys.Add(key);
                foreach (var key in previousDict.Keys) allCategoryKeys.Add(key);

                var comparisons = new List<MonthlyComparison>();
                foreach (var categoryKey in allCategoryKeys)
                {
                    var (categoryId, transactionType) = categoryKey;

                    var (selectedName, selectedAmount) = selectedDict.GetValueOrDefault(categoryKey, ("Unknown", 0));
                    var (previousName, previousAmount) = previousDict.GetValueOrDefault(categoryKey, ("Unknown", 0));

                    var categoryName = selectedName != "Unknown" ? selectedName : previousName;

                    var difference = selectedAmount - previousAmount;
                    var percentageChange = previousAmount != 0 ? (difference / previousAmount) * 100 :
                                          selectedAmount > 0 ? 100 : 0;

                    comparisons.Add(new MonthlyComparison
                    {
                        CategoryId = categoryId,
                        CategoryName = $"{categoryName} ({transactionType.ToString().ToLowerInvariant()})",
                        CurrentMonthAmount = Math.Round(selectedAmount, 2),
                        PreviousMonthAmount = Math.Round(previousAmount, 2),
                        Difference = Math.Round(difference, 2),
                        PercentageChange = Math.Round(percentageChange, 2)
                    });
                }

                // Sort by absolute difference (biggest changes first)
                return comparisons
                    .OrderByDescending(c => Math.Abs(c.Difference))
                    .ToList();
            }
            catch (ArgumentException ex)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating monthly comparison");
                throw new Exception("Internal server error while generating monthly comparison", ex);
            }
        }

        public async Task<SpendingTrendsResponse> GetSpendingTrendsAsync(int userId, int months)
        {
            try
            {
                if (months < 1 || months > 12)
                    throw new ArgumentException("Months parameter must be between 1 and 12");

                var endDate = DateTime.UtcNow.Date;
                var startDate = endDate.AddMonths(-months + 1).AddDays(1 - endDate.Day);

                var user = await _context.Users.FindAsync(userId);
                var displayCurrency = user?.DefaultCurrency?.ToUpper() ?? "USD";

                var monthlyData = await _context.Transactions
                    .Include(t => t.Wallet)
                    .Where(t => t.UserId == userId &&
                               t.IsActive &&
                               t.TransactionDate.Date >= startDate &&
                               t.TransactionDate.Date <= endDate &&
                               (t.Type == TransactionType.INCOME || t.Type == TransactionType.EXPENSE))
                    .GroupBy(t => new
                    {
                        Year = t.TransactionDate.Year,
                        Month = t.TransactionDate.Month,
                        t.Type
                    })
                    .Select(g => new
                    {
                        g.Key.Year,
                        g.Key.Month,
                        g.Key.Type,
                        TotalAmount = g.Sum(t => t.Amount)
                    })
                    .ToListAsync();

                var monthlyTotals = new Dictionary<string, MonthlyTrend>();
                foreach (var result in monthlyData)
                {
                    var key = $"{result.Year}-{result.Month:00}";
                    if (!monthlyTotals.ContainsKey(key))
                    {
                        var date = new DateTime(result.Year, result.Month, 1);
                        monthlyTotals[key] = new MonthlyTrend
                        {
                            Year = result.Year,
                            Month = result.Month,
                            TotalSpent = 0,
                            TotalIncome = 0,
                            MonthName = key,
                            DisplayName = date.ToString("MMM yyyy")
                        };
                    }

                    var convertedAmount = await ConvertTransactionAmount(result.TotalAmount, userId, displayCurrency);

                    if (result.Type == TransactionType.EXPENSE)
                    {
                        monthlyTotals[key].TotalSpent = convertedAmount;
                    }
                    else if (result.Type == TransactionType.INCOME)
                    {
                        monthlyTotals[key].TotalIncome = convertedAmount;
                    }
                }

                var completeMonthlyData = new List<MonthlyTrend>();
                var current = startDate;
                while (current <= endDate)
                {
                    var monthKey = $"{current.Year}-{current.Month:00}";
                    if (monthlyTotals.TryGetValue(monthKey, out var existingMonth))
                    {
                        completeMonthlyData.Add(existingMonth);
                    }
                    else
                    {
                        completeMonthlyData.Add(new MonthlyTrend
                        {
                            Year = current.Year,
                            Month = current.Month,
                            TotalSpent = 0,
                            TotalIncome = 0,
                            MonthName = monthKey,
                            DisplayName = current.ToString("MMM yyyy")
                        });
                    }
                    current = current.AddMonths(1);
                }

                var totalSpent = completeMonthlyData.Sum(m => m.TotalSpent);
                var totalIncome = completeMonthlyData.Sum(m => m.TotalIncome);
                var averageMonthlySpent = completeMonthlyData.Any() ?
                    totalSpent / completeMonthlyData.Count : 0;

                return new SpendingTrendsResponse
                {
                    MonthlySummary = completeMonthlyData,
                    Summary = new TrendsSummary
                    {
                        TotalSpent = Math.Round(totalSpent, 2),
                        TotalIncome = Math.Round(totalIncome, 2),
                        NetFlow = Math.Round(totalIncome - totalSpent, 2),
                        AverageMonthlySpent = Math.Round(averageMonthlySpent, 2),
                        MonthsAnalyzed = completeMonthlyData.Count
                    },
                    AnalysisPeriod = new AnalysisPeriod
                    {
                        StartDate = startDate.ToString("yyyy-MM-dd"),
                        EndDate = endDate.ToString("yyyy-MM-dd"),
                        MonthsAnalyzed = months
                    }
                };
            }
            catch (ArgumentException ex)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating spending trends");
                throw new Exception("Internal server error while generating spending trends", ex);
            }
        }

        public async Task<List<object>> GetTopCategoriesCurrentMonthAsync(int userId)
        {
            try
            {
                var today = DateTime.UtcNow.Date;
                var startDate = new DateTime(today.Year, today.Month, 1);

                DateTime endDate;
                if (today.Month == 12)
                {
                    endDate = new DateTime(today.Year, 12, 31);
                }
                else
                {
                    endDate = new DateTime(today.Year, today.Month + 1, 1).AddDays(-1);
                }

                // Get user for currency conversion
                var user = await _context.Users.FindAsync(userId);
                var displayCurrency = user?.DefaultCurrency?.ToUpper() ?? "USD";

                var results = await _context.Transactions
                    .Include(t => t.Category)
                    .Include(t => t.Wallet)
                    .Where(t => t.UserId == userId &&
                               t.IsActive &&
                               t.Type == TransactionType.EXPENSE &&
                               t.TransactionDate.Date >= startDate &&
                               t.TransactionDate.Date <= endDate)
                    .GroupBy(t => new { t.Category.Id, t.Category.Name })
                    .Select(g => new
                    {
                        CategoryId = g.Key.Id,
                        CategoryName = g.Key.Name,
                        TotalAmount = g.Sum(t => t.Amount)
                    })
                    .OrderByDescending(g => g.TotalAmount)
                    .Take(3)
                    .ToListAsync();

                var topCategories = new List<object>();
                foreach (var result in results)
                {
                    var convertedAmount = await ConvertTransactionAmount(result.TotalAmount, userId, displayCurrency);

                    topCategories.Add(new
                    {
                        category_id = result.CategoryId,
                        category_name = result.CategoryName,
                        total_amount = Math.Round(convertedAmount, 2).ToString("F2")
                    });
                }

                return topCategories;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting top categories");
                throw new Exception("Internal server error while getting top categories", ex);
            }
        }

        public async Task<List<object>> GetAverageSpendingAsync(int userId, string period)
        {
            try
            {
                if (period != "year" && period != "month" && period != "day")
                    throw new ArgumentException("Invalid period. Use 'year', 'month' or 'day'");

                var today = DateTime.UtcNow.Date;
                var currentYear = today.Year;

                // Get user for currency conversion
                var user = await _context.Users.FindAsync(userId);
                var displayCurrency = user?.DefaultCurrency?.ToUpper() ?? "USD";

                var results = await _context.Transactions
                    .Include(t => t.Category)
                    .Include(t => t.Wallet)
                    .Where(t => t.UserId == userId &&
                               t.Type == TransactionType.EXPENSE &&
                               t.TransactionDate.Year == currentYear)
                    .GroupBy(t => new { t.Category.Id, t.Category.Name })
                    .Select(g => new
                    {
                        CategoryId = g.Key.Id,
                        CategoryName = g.Key.Name,
                        TotalYearSpent = g.Sum(t => t.Amount),
                        TransactionCount = g.Count()
                    })
                    .ToListAsync();

                var response = new List<object>();
                foreach (var result in results)
                {
                    var totalYearSpent = await ConvertTransactionAmount(result.TotalYearSpent, userId, displayCurrency);

                    var monthlyAvg = totalYearSpent / 12;
                    var dailyAvg = monthlyAvg / 30;

                    object item;
                    if (period == "year")
                    {
                        item = new
                        {
                            category_id = result.CategoryId,
                            category_name = result.CategoryName,
                            total_period_spent = Math.Round(totalYearSpent, 2).ToString("F2"),
                            transactions = result.TransactionCount,
                            period_type = "year"
                        };
                    }
                    else if (period == "month")
                    {
                        item = new
                        {
                            category_id = result.CategoryId,
                            category_name = result.CategoryName,
                            average_monthly_spending = Math.Round(monthlyAvg, 2).ToString("F2"),
                            total_period_spent = Math.Round(totalYearSpent, 2).ToString("F2"),
                            transactions = result.TransactionCount,
                            period_type = "month"
                        };
                    }
                    else // day
                    {
                        item = new
                        {
                            category_id = result.CategoryId,
                            category_name = result.CategoryName,
                            average_daily_spending = Math.Round(dailyAvg, 2).ToString("F2"),
                            average_monthly_spending = Math.Round(monthlyAvg, 2).ToString("F2"),
                            total_period_spent = Math.Round(totalYearSpent, 2).ToString("F2"),
                            transactions = result.TransactionCount,
                            period_type = "day"
                        };
                    }

                    response.Add(item);
                }

                return response;
            }
            catch (ArgumentException ex)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting average spending");
                throw new Exception("Internal server error while getting average spending", ex);
            }
        }

        public async Task<SavingsTrendsResponse> GetSavingsTrendsAsync(int userId, int months)
        {
            try
            {
                if (months < 1 || months > 12)
                    throw new ArgumentException("Months parameter must be between 1 and 12");

                var today = DateTime.UtcNow;
                var endDate = new DateTime(today.Year, today.Month, 1);
                var startDate = endDate.AddMonths(-(months - 1));

                // Query savings goals for the date range
                var savingsData = await _context.MonthlySavingsGoals
                    .Where(g => g.UserId == userId && g.IsActive &&
                               ((g.Year > startDate.Year) || (g.Year == startDate.Year && g.Month >= startDate.Month)) &&
                               ((g.Year < endDate.Year) || (g.Year == endDate.Year && g.Month <= endDate.Month)))
                    .OrderBy(g => g.Year).ThenBy(g => g.Month)
                    .ToListAsync();

                // Build monthly trends
                var monthlyTrends = new List<SavingsTrendItem>();
                var current = startDate;
                
                while (current <= endDate)
                {
                    var goal = savingsData.FirstOrDefault(g => g.Year == current.Year && g.Month == current.Month);
                    
                    var savedAmount = goal?.CurrentSaved ?? 0;
                    var targetAmount = goal?.TargetAmount ?? 0;
                    var achievementRate = targetAmount > 0 ? (savedAmount / targetAmount) * 100 : 0;

                    monthlyTrends.Add(new SavingsTrendItem
                    {
                        Year = current.Year,
                        Month = current.Month,
                        SavedAmount = Math.Round(savedAmount, 2),
                        TargetAmount = Math.Round(targetAmount, 2),
                        AchievementRate = Math.Round(achievementRate, 2),
                        MonthName = $"{current.Year}-{current.Month:00}",
                        DisplayName = current.ToString("MMM yyyy")
                    });

                    current = current.AddMonths(1);
                }

                // Calculate summary
                var totalSaved = monthlyTrends.Sum(m => m.SavedAmount);
                var totalTarget = monthlyTrends.Sum(m => m.TargetAmount);
                var monthsWithTargets = monthlyTrends.Count(m => m.TargetAmount > 0);
                var avgAchievementRate = monthsWithTargets > 0 
                    ? monthlyTrends.Where(m => m.TargetAmount > 0).Average(m => m.AchievementRate) 
                    : 0;

                return new SavingsTrendsResponse
                {
                    MonthlyTrends = monthlyTrends,
                    Summary = new SavingsSummary
                    {
                        TotalSaved = Math.Round(totalSaved, 2),
                        TotalTarget = Math.Round(totalTarget, 2),
                        AverageAchievementRate = Math.Round(avgAchievementRate, 2),
                        MonthsTracked = monthlyTrends.Count
                    },
                    AnalysisPeriod = new AnalysisPeriod
                    {
                        StartDate = startDate.ToString("yyyy-MM-dd"),
                        EndDate = endDate.ToString("yyyy-MM-dd"),
                        MonthsAnalyzed = months
                    }
                };
            }
            catch (ArgumentException ex)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating savings trends");
                throw new Exception("Internal server error while generating savings trends", ex);
            }
        }

        public async Task<SavingsForecastResponse> ForecastSavingsAsync(int userId, int monthsAhead)
        {
            try
            {
                if (monthsAhead < 1 || monthsAhead > 12)
                    throw new ArgumentException("Months ahead must be between 1 and 12");

                // Get savings wallets only
                var savingsWallets = await _context.Wallets
                    .Where(w => w.UserId == userId && w.WalletType == WalletType.SAVINGS && w.DeleteDateTime == null)
                    .ToListAsync();

                decimal currentSavings = savingsWallets.Sum(w => w.Balance);

                // Get last 6 months of savings data to calculate average
                var today = DateTime.UtcNow;
                var startDate = today.AddMonths(-6);
                
                var historicalSavings = await _context.MonthlySavingsGoals
                    .Where(g => g.UserId == userId && g.IsActive &&
                               ((g.Year > startDate.Year) || (g.Year == startDate.Year && g.Month >= startDate.Month)) &&
                               ((g.Year < today.Year) || (g.Year == today.Year && g.Month <= today.Month)))
                    .OrderBy(g => g.Year).ThenBy(g => g.Month)
                    .ToListAsync();

                // Calculate average monthly saving
                decimal averageMonthlySaving = 0;
                if (historicalSavings.Count > 1)
                {
                    var totalIncrease = historicalSavings.Last().CurrentSaved - historicalSavings.First().CurrentSaved;
                    var monthsDiff = historicalSavings.Count - 1;
                    if (monthsDiff > 0)
                    {
                        averageMonthlySaving = totalIncrease / monthsDiff;
                    }
                }
                else if (historicalSavings.Count == 1)
                {
                    // If only one month of data, use that month's savings as average
                    averageMonthlySaving = historicalSavings.First().CurrentSaved;
                }

                // Generate projections
                var projections = new List<ForecastMonth>();
                var cumulativeTotal = currentSavings;
                var current = today.AddMonths(1);

                for (int i = 0; i < monthsAhead; i++)
                {
                    cumulativeTotal += averageMonthlySaving;
                    
                    projections.Add(new ForecastMonth
                    {
                        Month = current.ToString("MMM yyyy"),
                        ProjectedAmount = Math.Round(averageMonthlySaving, 2),
                        CumulativeTotal = Math.Round(Math.Max(0, cumulativeTotal), 2)
                    });

                    current = current.AddMonths(1);
                }

                return new SavingsForecastResponse
                {
                    CurrentSavings = Math.Round(currentSavings, 2),
                    AverageMonthlySaving = Math.Round(averageMonthlySaving, 2),
                    MonthsAhead = monthsAhead,
                    Projections = projections,
                    ForecastDate = today.ToString("yyyy-MM-dd")
                };
            }
            catch (ArgumentException ex)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error forecasting savings");
                throw new Exception("Internal server error while forecasting savings", ex);
            }
        }

        public async Task<SpendingForecastResponse> ForecastSpendingAsync(int userId)
        {
            try
            {
                var today = DateTime.UtcNow;
                var startDate = new DateTime(today.Year, today.Month, 1);
                var daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);
                var daysElapsed = today.Day;

                // Get current month expenses
                var expenses = await _context.Transactions
                    .Where(t => t.UserId == userId && 
                               t.IsActive &&
                               t.Type == TransactionType.EXPENSE &&
                               t.TransactionDate.Date >= startDate &&
                               t.TransactionDate.Date <= today)
                    .SumAsync(t => t.Amount);

                decimal spentSoFar = await ConvertTransactionAmount(expenses, userId, 
                    (await _context.Users.FindAsync(userId))?.DefaultCurrency?.ToUpper() ?? "USD");
                
                decimal dailyAverage = daysElapsed > 0 ? spentSoFar / daysElapsed : 0;
                decimal forecastEndOfMonth = dailyAverage * daysInMonth;

                string confidence;
                if (daysElapsed > 20)
                    confidence = "high";
                else if (daysElapsed > 10)
                    confidence = "medium";
                else
                    confidence = "low";

                return new SpendingForecastResponse
                {
                    SpentSoFar = Math.Round(spentSoFar, 2),
                    DailyAverageSpending = Math.Round(dailyAverage, 2),
                    ForecastEndOfMonth = Math.Round(forecastEndOfMonth, 2),
                    DaysElapsed = daysElapsed,
                    DaysInMonth = daysInMonth,
                    Confidence = confidence
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error forecasting spending");
                throw new Exception("Internal server error while forecasting spending", ex);
            }
        }

        public async Task<SavingSuggestionsResponse> GetSavingSuggestionsAsync(int userId)
        {
            try
            {
                var suggestions = new List<SuggestionItem>();
                var today = DateTime.UtcNow;
                var user = await _context.Users.FindAsync(userId);
                var displayCurrency = user?.DefaultCurrency?.ToUpper() ?? "USD";

                // Get current month data
                var startDate = new DateTime(today.Year, today.Month, 1);
                var endDate = startDate.AddMonths(1).AddDays(-1);

                var currentMonthData = await _context.Transactions
                    .Where(t => t.UserId == userId && 
                               t.IsActive &&
                               t.TransactionDate.Date >= startDate &&
                               t.TransactionDate.Date <= endDate &&
                               (t.Type == TransactionType.EXPENSE || t.Type == TransactionType.INCOME))
                    .ToListAsync();

                var currentExpenses = currentMonthData
                    .Where(t => t.Type == TransactionType.EXPENSE)
                    .Sum(t => t.Amount);
                
                var currentIncomes = currentMonthData
                    .Where(t => t.Type == TransactionType.INCOME)
                    .Sum(t => t.Amount);

                var convertedExpenses = await ConvertTransactionAmount(currentExpenses, userId, displayCurrency);
                var convertedIncomes = await ConvertTransactionAmount(currentIncomes, userId, displayCurrency);
                var netFlow = convertedIncomes - convertedExpenses;

                // Get historical average (last 6 months)
                var historicalStart = startDate.AddMonths(-6);
                var historicalExpenses = await _context.Transactions
                    .Where(t => t.UserId == userId &&
                               t.IsActive &&
                               t.Type == TransactionType.EXPENSE &&
                               t.TransactionDate.Date >= historicalStart &&
                               t.TransactionDate.Date < startDate)
                    .GroupBy(t => new { t.TransactionDate.Year, t.TransactionDate.Month })
                    .Select(g => g.Sum(t => t.Amount))
                    .ToListAsync();

                decimal historicalAverage = historicalExpenses.Any() 
                    ? historicalExpenses.Average() 
                    : convertedExpenses;
                
                var convertedHistoricalAvg = await ConvertTransactionAmount(
                    (decimal)historicalAverage, userId, displayCurrency);

                // Rule 1: Overspending Alert
                if (convertedExpenses > convertedHistoricalAvg * 1.3m)
                {
                    var overspendPercentage = ((convertedExpenses - convertedHistoricalAvg) / convertedHistoricalAvg) * 100;
                    suggestions.Add(new SuggestionItem
                    {
                        Type = "alert",
                        Title = "Overspending detected",
                        Message = $"You're spending {overspendPercentage:F0}% more than your historical average. Consider reviewing your expenses."
                    });
                }

                // Rule 2: Positive Cash Flow - Suggest saving
                if (netFlow > 0)
                {
                    var suggestedSavings = netFlow * 0.5m;
                    suggestions.Add(new SuggestionItem
                    {
                        Type = "suggestion",
                        Title = "Positive cash flow opportunity",
                        Message = $"You have a surplus of {netFlow:F2} {displayCurrency}. Consider saving {suggestedSavings:F2} this month.",
                        Amount = suggestedSavings
                    });
                }

                // Rule 3: High spending category alert
                if (convertedExpenses > 0)
                {
                    var topCategory = await _context.Transactions
                        .Include(t => t.Category)
                        .Where(t => t.UserId == userId &&
                                   t.IsActive &&
                                   t.Type == TransactionType.EXPENSE &&
                                   t.TransactionDate.Date >= startDate &&
                                   t.TransactionDate.Date <= endDate)
                        .GroupBy(t => new { t.CategoryId, t.Category.Name })
                        .Select(g => new { CategoryId = g.Key.CategoryId, CategoryName = g.Key.Name, Total = g.Sum(t => t.Amount) })
                        .OrderByDescending(g => g.Total)
                        .FirstOrDefaultAsync();

                    if (topCategory != null)
                    {
                        var convertedTopCategory = await ConvertTransactionAmount(topCategory.Total, userId, displayCurrency);
                        var categoryPercentage = (convertedTopCategory / convertedExpenses) * 100;

                        if (categoryPercentage > 40)
                        {
                            suggestions.Add(new SuggestionItem
                            {
                                Type = "opportunity",
                                Title = "High spending category",
                                Message = $"{topCategory.CategoryName} accounts for {categoryPercentage:F0}% of your expenses. Look for ways to reduce spending here.",
                                Amount = convertedTopCategory
                            });
                        }
                    }
                }

                // Add default positive message if no suggestions
                if (!suggestions.Any())
                {
                    suggestions.Add(new SuggestionItem
                    {
                        Type = "suggestion",
                        Title = "Great job!",
                        Message = "Your spending is within normal range. Keep tracking your finances!"
                    });
                }

                return new SavingSuggestionsResponse
                {
                    Suggestions = suggestions,
                    GeneratedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating saving suggestions");
                throw new Exception("Internal server error while generating saving suggestions", ex);
            }
        }

        #region Helper Methods

        private (DateTime Start, DateTime End) GetMonthRange(DateTime date)
        {
            var start = new DateTime(date.Year, date.Month, 1);
            var end = start.AddMonths(1).AddDays(-1);
            return (start, end);
        }

        private async Task<decimal> ConvertTransactionAmount(decimal amount, int userId, string targetCurrency)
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

        private decimal ToFloatRound(decimal value, int places = 2)
        {
            return Math.Round(value, places);
        }

        #endregion
    }
}