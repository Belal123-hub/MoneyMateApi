using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Analytics
{
    public class CategorySummary
    {
        [Required]
        [JsonPropertyName("category_id")]
        public int CategoryId { get; set; }
        [Required]
        [JsonPropertyName("category_name")]
        public string CategoryName { get; set; } = string.Empty;
        [Required]
        [JsonPropertyName("category_type")]
        public string CategoryType { get; set; } = string.Empty;
        [Required]
        [JsonPropertyName("total_amount")]
        public decimal TotalAmount { get; set; } = 0; // Change from string to decimal
        [Required]
        [JsonPropertyName("transaction_count")]
        public int TransactionCount { get; set; }
    }
}