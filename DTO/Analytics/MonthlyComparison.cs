using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Analytics
{
    public class MonthlyComparison
    {
        [Required]
        [JsonPropertyName("category_id")]
        public int CategoryId { get; set; }

        [Required]
        [JsonPropertyName("category_name")]
        public string CategoryName { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("current_month_amount")]
        public decimal CurrentMonthAmount { get; set; } = 0; // Change from string to decimal

        [Required]
        [JsonPropertyName("previous_month_amount")]
        public decimal PreviousMonthAmount { get; set; } = 0; // Change from string to decimal

        [Required]
        [JsonPropertyName("difference")]
        public decimal Difference { get; set; } = 0; // Change from string to decimal

        [Required]
        [JsonPropertyName("percentage_change")]
        public decimal PercentageChange { get; set; } = 0; // Change from string to decimal
    }
}