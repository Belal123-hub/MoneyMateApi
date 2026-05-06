using System.Text.Json.Serialization;

namespace DTO.User
{
    /// <summary>
    /// DTO for user statistics
    /// </summary>
    public class UserStatsDto
    {
        [JsonPropertyName("wallet_count")]
        public int WalletCount { get; set; }
        [JsonPropertyName("total_transactions")]
        public int TotalTransactions { get; set; }
        [JsonPropertyName("expense_count")]
        public int ExpenseCount { get; set; }
        [JsonPropertyName("income_count")]
        public int IncomeCount { get; set; }
    }
}



