using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.SavingsGoal
{
    public class SavingsGoalResponse
    {
        [Required]
        [JsonPropertyName("id")]
        public int Id { get; set; }
        [Required]
        [JsonPropertyName("month")]
        public int Month { get; set; }
        [Required]
        [JsonPropertyName("year")]
        public int Year { get; set; }
        [Required]
        [JsonPropertyName("target_amount")]
        public decimal TargetAmount { get; set; }

        [JsonPropertyName("current_saved")]
        public decimal CurrentSaved { get; set; }
    }
}
