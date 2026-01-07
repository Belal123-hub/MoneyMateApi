using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace DTO.CategoryLimit
{
    public class CategoryLimitResponse
    {
        [Required]
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [Required]
        [JsonPropertyName("category_id")]
        public int CategoryId { get; set; }

        [Required]
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [Required]
        [JsonPropertyName("monthly_limit")]
        [RegularExpression(@"^(?!^[-+.]*$)[+-]?0*\d*\.?\d*$", ErrorMessage = "Invalid decimal format")]
        public string MonthlyLimit { get; set; } = "0.00";
    }
}