using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DTO.Analytics
{
    public class SuggestionItem
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty; // alert, suggestion, opportunity

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("amount")]
        public decimal? Amount { get; set; }
    }

    public class SavingSuggestionsResponse
    {
        [JsonPropertyName("suggestions")]
        public List<SuggestionItem> Suggestions { get; set; } = new();

        [JsonPropertyName("generated_at")]
        public string GeneratedAt { get; set; } = string.Empty;
    }
}
