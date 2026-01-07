using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace DTO.Budget
{
    public class BudgetUpdate
    {
        [JsonPropertyName("monthly_limit")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string? MonthlyLimit { get; set; }

        [JsonPropertyName("daily_limit")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string? DailyLimit { get; set; }
    }
}