using System.Text.Json.Serialization;

namespace DTO.Enums
{
    /// <summary>
    /// Transaction type enumeration matching Python TransactionType enum
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TransactionType
    {
        [JsonPropertyName("income")]
        INCOME,

        [JsonPropertyName("expense")]
        EXPENSE,

        [JsonPropertyName("transfer")]
        TRANSFER
    }
}