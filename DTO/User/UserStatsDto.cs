namespace DTO.User
{
    /// <summary>
    /// DTO for user statistics
    /// </summary>
    public class UserStatsDto
    {
        public int WalletCount { get; set; }
        public int TotalTransactions { get; set; }
        public int ExpenseTransactions { get; set; }
        public int IncomeTransactions { get; set; }
    }
}



