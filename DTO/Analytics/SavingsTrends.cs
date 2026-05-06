using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DTO.Analytics
{
    public class SavingsTrendItem
    {
        [JsonPropertyName("year")]
        public int Year { get; set; }

        [JsonPropertyName("month")]
        public int Month { get; set; }

        [JsonPropertyName("saved_amount")]
        public decimal SavedAmount { get; set; }

        [JsonPropertyName("target_amount")]
        public decimal TargetAmount { get; set; }

        [JsonPropertyName("achievement_rate")]
        public decimal AchievementRate { get; set; }

        [JsonPropertyName("month_name")]
        public string MonthName { get; set; } = string.Empty;

        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; } = string.Empty;
    }

    public class SavingsSummary
    {
        [JsonPropertyName("total_saved")]
        public decimal TotalSaved { get; set; }

        [JsonPropertyName("total_target")]
        public decimal TotalTarget { get; set; }

        [JsonPropertyName("average_achievement_rate")]
        public decimal AverageAchievementRate { get; set; }

        [JsonPropertyName("months_tracked")]
        public int MonthsTracked { get; set; }
    }

    public class SavingsTrendsResponse
    {
        [JsonPropertyName("monthly_trends")]
        public List<SavingsTrendItem> MonthlyTrends { get; set; } = new();

        [JsonPropertyName("summary")]
        public SavingsSummary Summary { get; set; } = new();

        [JsonPropertyName("analysis_period")]
        public AnalysisPeriod AnalysisPeriod { get; set; } = new();
    }
}
