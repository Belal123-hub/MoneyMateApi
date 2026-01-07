using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace DTO.FinancialSummary
{
    public class FinancialSummaryResponse
    {
        [Required]
        [JsonPropertyName("month")]
        public int Month { get; set; }

        [Required]
        [JsonPropertyName("year")]
        public int Year { get; set; }

        [Required]
        [JsonPropertyName("total_income")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string TotalIncome { get; set; } = "0.00"; // Keep as string with pattern

        [Required]
        [JsonPropertyName("total_spent")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string TotalSpent { get; set; } = "0.00"; // Keep as string with pattern

        [Required]
        [JsonPropertyName("total_saved")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string TotalSaved { get; set; } = "0.00"; // Keep as string with pattern
        
        [Required]
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [Required]
        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }

        [Required]
        [JsonPropertyName("currency")]
        public string Currency { get; set; } = "USD";
    }
}