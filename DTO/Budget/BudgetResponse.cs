using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace DTO.Budget
{
    public class BudgetResponse
    {
        [Required]
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("monthly_limit")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string MonthlyLimit { get; set; } = "0.00";

        [JsonPropertyName("daily_limit")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string DailyLimit { get; set; } = "0.00";

        [Required]
        [JsonPropertyName("month")]
        public int Month { get; set; }

        [Required]
        [JsonPropertyName("year")]
        public int Year { get; set; }

        [Required]
        [JsonPropertyName("monthly_spent")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string MonthlySpent { get; set; } = "0.00";

        [Required]
        [JsonPropertyName("daily_spent")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string DailySpent { get; set; } = "0.00";

        [Required]
        [JsonPropertyName("last_updated_date")]
        public string LastUpdatedDate { get; set; } = DateTime.UtcNow.ToString("yyyy-MM-dd");

        [Required]
        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        // REMOVE calculated properties from DTO - they're not in Python API
        // public decimal GetRemainingMonthlyDecimal() { ... }
        // public decimal GetRemainingDailyDecimal() { ... }
        // etc.
    }
}