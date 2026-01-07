using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace DTO.CategoryLimit
{
    public class CategoryLimitUpdate
    {
        [Required]
        [JsonPropertyName("monthly_limit")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string MonthlyLimit { get; set; } = "0.00";
    }
}