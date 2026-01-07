using System.Text.Json.Serialization;

namespace DTO.Enums
{
    /// <summary>
    /// Wallet type enumeration matching Python WalletType enum
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WalletType
    {
        [JsonPropertyName("cash")]
        CASH,

        [JsonPropertyName("card")]
        CARD,

        [JsonPropertyName("e_wallet")]
        E_WALLET,

        [JsonPropertyName("savings")]
        SAVINGS,

        [JsonPropertyName("investment")]
        INVESTMENT,
        [JsonPropertyName("other")]
        OTHER

    }
}

