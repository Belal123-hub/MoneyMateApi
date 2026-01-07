using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace DTO.CategoryLimit
{
    public class CategoryLimitOverviewItem
    {
        [Required]
        [JsonPropertyName("category_id")]
        public int CategoryId { get; set; }

        [Required]
        [JsonPropertyName("category_name")]
        public string CategoryName { get; set; } = string.Empty;

        [Required]
        [JsonPropertyName("category_color")]
        public string? CategoryColor { get; set; }

        [Required]
        [JsonPropertyName("category_icon")]
        public string? CategoryIcon { get; set; }

        [Required]
        [JsonPropertyName("monthly_limit")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string MonthlyLimit { get; set; } = "0.00";

        [Required]
        [JsonPropertyName("monthly_spent")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string MonthlySpent { get; set; } = "0.00";
    }
}