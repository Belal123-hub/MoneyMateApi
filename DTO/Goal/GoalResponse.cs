using System.Text.Json.Serialization;
using DTO.Converters;

namespace DTO.Goal
{
    public class GoalResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("goal_amount")]
        public decimal GoalAmount { get; set; }

        [JsonPropertyName("current_amount")]
        public decimal CurrentAmount { get; set; }

        [JsonPropertyName("currency")]
        public string Currency { get; set; } = "USD";

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("deadline")]
        [JsonConverter(typeof(NullableDateTimeConverter))]
        public DateTime? Deadline { get; set; }

        [JsonPropertyName("image_url")]
        public string? ImageUrl { get; set; }

        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [JsonPropertyName("created_at")]
        [JsonConverter(typeof(DateTimeConverter))]
        public DateTime CreatedAt { get; set; }
    }
}
