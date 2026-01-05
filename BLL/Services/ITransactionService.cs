using DTO.Transaction;

namespace BLL.Services
{
    public interface ITransactionService
    {
        Task<TransactionResponse> CreateTransactionAsync(int userId, TransactionCreate request);
        Task<List<TransactionResponse>> GetWalletTransactionsAsync(int userId, int walletId, int limit = 10);
        Task<List<TransactionResponse>> GetTransactionsByTagAsync(int userId, int tagId);
        Task<List<TransactionResponse>> GetUserTransactionsAsync(int userId);
        Task DeleteTransactionAsync(int userId, int transactionId);
        Task<TransferResponse> TransferFundsAsync(int userId, TransferCreate request);
    }
}