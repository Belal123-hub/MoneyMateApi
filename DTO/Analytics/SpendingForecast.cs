using System.Text.Json.Serialization;

namespace DTO.Analytics
{
    public class SpendingForecastResponse
    {
        [JsonPropertyName("spent_so_far")]
        public decimal SpentSoFar { get; set; }

        [JsonPropertyName("daily_average_spending")]
        public decimal DailyAverageSpending { get; set; }

        [JsonPropertyName("forecast_end_of_month")]
        public decimal ForecastEndOfMonth { get; set; }

        [JsonPropertyName("days_elapsed")]
        public int DaysElapsed { get; set; }

        [JsonPropertyName("days_in_month")]
        public int DaysInMonth { get; set; }

        [JsonPropertyName("confidence")]
        public string Confidence { get; set; } = string.Empty;
    }
}
