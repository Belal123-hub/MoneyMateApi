using DTO.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Transaction
{
    public class TransactionBase
    {
        [Required]
        [StringLength(30)]
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Range(0.01, double.MaxValue)]
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("note")]
        public string? Note { get; set; }

        [Required]
        [JsonPropertyName("type")]
        public TransactionType Type { get; set; }

        [Required]
        [JsonPropertyName("transaction_date")]
        public DateTime TransactionDate { get; set; }

        [Required]
        [JsonPropertyName("wallet_id")]
        public int WalletId { get; set; }

        [Required]
        [JsonPropertyName("category_id")]
        public int CategoryId { get; set; }
    }
}