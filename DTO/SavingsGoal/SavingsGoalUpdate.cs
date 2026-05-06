using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.SavingsGoal
{
    public class SavingsGoalUpdate
    {
        [Required]
        [JsonPropertyName("target_amount")]
        public decimal TargetAmount { get; set; }
    }
}
