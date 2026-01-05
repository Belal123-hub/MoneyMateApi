using System.Text.Json.Serialization;

namespace DTO.Wallet
{
    public class WalletResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("currency")]
        public string Currency { get; set; } = "USD";

        [JsonPropertyName("balance")]
        public decimal Balance { get; set; }

        [JsonPropertyName("wallet_type")]
        public string WalletType { get; set; } = "cash"; // Store as string for JSON

        [JsonIgnore] // Optional: Keep enum for internal use
        public DTO.Enums.WalletType WalletTypeEnum
        {
            get => Enum.Parse<DTO.Enums.WalletType>(WalletType, true);
            set => WalletType = value.ToString().ToLower();
        }

        [JsonPropertyName("card_number")]
        public string? CardNumber { get; set; }

        [JsonPropertyName("color")]
        public string Color { get; set; } = "#3B82F6";

        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [JsonPropertyName("created_at")]
        public DateTime CreatedAt { get; set; }
    }
}