using DTO.Analytics;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BLL.Services
{
    public interface IAnalyticsService
    {
        Task<PeriodSummary> GetCategorySummaryAsync(int userId, DateTime startDate, DateTime endDate);
        Task<List<MonthlyComparison>> GetMonthlyComparisonAsync(int userId, string month);
        Task<SpendingTrendsResponse> GetSpendingTrendsAsync(int userId, int months);
        Task<List<object>> GetTopCategoriesCurrentMonthAsync(int userId);
        Task<List<object>> GetAverageSpendingAsync(int userId, string period);
        
        // New analytics endpoints
        Task<SavingsTrendsResponse> GetSavingsTrendsAsync(int userId, int months);
        Task<SavingsForecastResponse> ForecastSavingsAsync(int userId, int monthsAhead);
        Task<SpendingForecastResponse> ForecastSpendingAsync(int userId);
        Task<SavingSuggestionsResponse> GetSavingSuggestionsAsync(int userId);
    }
}