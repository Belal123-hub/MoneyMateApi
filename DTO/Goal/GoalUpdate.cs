using System.Text.Json.Serialization;

namespace DTO.Goal
{
    public class GoalUpdate
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("goal_amount")]
        public decimal? GoalAmount { get; set; }

        [JsonPropertyName("current_amount")]
        public decimal? CurrentAmount { get; set; }

        [JsonPropertyName("currency")]
        public string? Currency { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("deadline")]
        public DateTime? Deadline { get; set; }
    }
}
