using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DTO.Analytics
{
    public class ForecastMonth
    {
        [JsonPropertyName("month")]
        public string Month { get; set; } = string.Empty;

        [JsonPropertyName("projected_amount")]
        public decimal ProjectedAmount { get; set; }

        [JsonPropertyName("cumulative_total")]
        public decimal CumulativeTotal { get; set; }
    }

    public class SavingsForecastResponse
    {
        [JsonPropertyName("current_savings")]
        public decimal CurrentSavings { get; set; }

        [JsonPropertyName("average_monthly_saving")]
        public decimal AverageMonthlySaving { get; set; }

        [JsonPropertyName("months_ahead")]
        public int MonthsAhead { get; set; }

        [JsonPropertyName("projections")]
        public List<ForecastMonth> Projections { get; set; } = new();

        [JsonPropertyName("forecast_date")]
        public string ForecastDate { get; set; } = string.Empty;
    }
}
