using System.Text.Json.Serialization;
using DTO.Converters;

namespace DTO.Wallet
{
    /// <summary>
    /// DTO for user total balance response
    /// </summary>
    public class WalletTotalBalanceResponse
    {
        [JsonPropertyName("total_balance")]
        public decimal TotalBalance { get; set; }

        [JsonPropertyName("currency")]
        public string Currency { get; set; } = "USD";

        [JsonPropertyName("wallets_count")]
        public int WalletsCount { get; set; }

        [JsonPropertyName("breakdown")]
        [JsonConverter(typeof(DictionaryStringDecimalConverter))]
        public Dictionary<string, decimal> Breakdown { get; set; } = new Dictionary<string, decimal>();
    }
}



