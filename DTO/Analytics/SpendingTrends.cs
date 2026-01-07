using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DTO.Analytics
{
    // Monthly summary item in Python returns these fields
    public class MonthlyTrend
    {
        [JsonPropertyName("year")]
        public int Year { get; set; }

        [JsonPropertyName("month")]
        public int Month { get; set; }

        [JsonPropertyName("total_spent")]
        public decimal TotalSpent { get; set; }

        [JsonPropertyName("total_income")]
        public decimal TotalIncome { get; set; }

        [JsonPropertyName("month_name")]
        public string MonthName { get; set; } = string.Empty;

        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; } = string.Empty;
    }

    // Summary object in Python
    public class TrendsSummary
    {
        [JsonPropertyName("total_spent")]
        public decimal TotalSpent { get; set; }

        [JsonPropertyName("total_income")]
        public decimal TotalIncome { get; set; }

        [JsonPropertyName("net_flow")]
        public decimal NetFlow { get; set; }

        [JsonPropertyName("average_monthly_spent")]
        public decimal AverageMonthlySpent { get; set; }

        [JsonPropertyName("months_analyzed")]
        public int MonthsAnalyzed { get; set; }
    }

    // Analysis period object in Python
    public class AnalysisPeriod
    {
        [JsonPropertyName("start_date")]
        public string StartDate { get; set; } = string.Empty;

        [JsonPropertyName("end_date")]
        public string EndDate { get; set; } = string.Empty;

        [JsonPropertyName("months_analyzed")]
        public int MonthsAnalyzed { get; set; }
    }

    // Main response structure matching Python dictionary
    public class SpendingTrendsResponse
    {
        [JsonPropertyName("monthly_summary")]
        public List<MonthlyTrend> MonthlySummary { get; set; } = new();

        [JsonPropertyName("summary")]
        public TrendsSummary Summary { get; set; } = new();

        [JsonPropertyName("analysis_period")]
        public AnalysisPeriod AnalysisPeriod { get; set; } = new();
    }
}