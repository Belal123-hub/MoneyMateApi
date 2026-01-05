using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Transaction
{
    public class TransferCreate
    {
        [Required]
        [JsonPropertyName("source_wallet_id")]
        public int SourceWalletId { get; set; }

        [Required]
        [JsonPropertyName("destination_wallet_id")]
        public int DestinationWalletId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue)]
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }

        [JsonPropertyName("note")]
        public string? Note { get; set; }
    }
}