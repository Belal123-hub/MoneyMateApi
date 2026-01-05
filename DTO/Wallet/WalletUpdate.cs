using DTO.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Wallet
{
    public class WalletUpdate
    {
        [StringLength(255)]
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [StringLength(3)]
        [JsonPropertyName("currency")]
        public string? Currency { get; set; }

        [JsonPropertyName("wallet_type")]
        public WalletType? WalletType { get; set; }

        [StringLength(50)]
        [JsonPropertyName("card_number")]
        public string? CardNumber { get; set; }

        [StringLength(7)]
        [JsonPropertyName("color")]
        public string? Color { get; set; }

        [JsonPropertyName("balance")]
        public decimal? Balance { get; set; }
    }
}