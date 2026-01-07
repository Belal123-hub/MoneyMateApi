using System.Text.Json.Serialization;

namespace DTO.Enums
{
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