using System.Text.Json.Serialization;

namespace DTO.Transaction
{
    public class TransferResponse
    {
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("source_transaction")]
        public TransactionResponse SourceTransaction { get; set; } = null!;

        [JsonPropertyName("destination_transaction")]
        public TransactionResponse DestinationTransaction { get; set; } = null!;

        [JsonPropertyName("exchange_rate")]
        public float ExchangeRate { get; set; }

        [JsonPropertyName("converted_amount")]
        public float ConvertedAmount { get; set; }
    }
}