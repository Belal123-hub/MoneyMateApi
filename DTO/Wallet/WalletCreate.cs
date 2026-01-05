using DTO.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Wallet
{
    public class WalletCreate
    {
        [Required]
        [StringLength(255)]
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(3)]
        [JsonPropertyName("currency")]
        public string Currency { get; set; } = "USD";

        [Required]
        [JsonPropertyName("wallet_type")]
        public WalletType WalletType { get; set; } // Use enum here

        [StringLength(50)]
        [JsonPropertyName("card_number")]
        public string? CardNumber { get; set; }

        [Required]
        [StringLength(7)]
        [JsonPropertyName("color")]
        public string Color { get; set; } = "#3B82F6";

        [JsonPropertyName("balance")]
        public decimal Balance { get; set; } = 0.00m;
    }
}