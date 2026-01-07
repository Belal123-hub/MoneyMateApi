using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Analytics
{
    public class PeriodSummary
    {
        [Required]
        [JsonPropertyName("expenses")]
        public List<CategorySummary> Expenses { get; set; } = new();

        [Required]
        [JsonPropertyName("incomes")]
        public List<CategorySummary> Incomes { get; set; } = new();

        [Required]
        [JsonPropertyName("total_expenses")]
        public decimal TotalExpenses { get; set; } = 0; // Change from string to decimal

        [Required]
        [JsonPropertyName("total_incomes")]
        public decimal TotalIncomes { get; set; } = 0; // Change from string to decimal

        [Required]
        [JsonPropertyName("net_flow")]
        public decimal NetFlow { get; set; } = 0; // Change from string to decimal
    }
}