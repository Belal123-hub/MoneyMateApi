using System.Text.Json.Serialization;

namespace DTO.Goal
{
    public class GoalCreate
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("goal_amount")]
        public decimal GoalAmount { get; set; }

        [JsonPropertyName("currency")]
        public string Currency { get; set; } = "USD";

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("deadline")]
        public DateTime? Deadline { get; set; }
    }
}
