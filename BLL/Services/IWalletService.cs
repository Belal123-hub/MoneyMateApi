using DTO.Wallet;

namespace BLL.Services
{
    /// <summary>
    /// Service interface for wallet management operations
    /// </summary>
    public interface IWalletService
    {
        /// <summary>
        /// Gets total balance across all user's wallets
        /// </summary>
        Task<WalletTotalBalanceResponse> GetUserTotalBalanceAsync(int userId);

        /// <summary>
        /// Creates a new wallet for the user
        /// </summary>
        Task<WalletResponse> CreateWalletAsync(int userId, WalletCreate request);

        /// <summary>
        /// Gets all wallets for the user
        /// </summary>
        Task<List<WalletResponse>> GetWalletsAsync(int userId);

        /// <summary>
        /// Gets a specific wallet by ID
        /// </summary>
        Task<WalletResponse> GetWalletAsync(int userId, int walletId);

        /// <summary>
        /// Gets wallet balance
        /// </summary>
        Task<decimal> GetWalletBalanceAsync(int userId, int walletId);

        /// <summary>
        /// Updates an existing wallet
        /// </summary>
        Task<WalletResponse> UpdateWalletAsync(int userId, int walletId, WalletUpdate request);

        /// <summary>
        /// Deletes a wallet
        /// </summary>
        Task DeleteWalletAsync(int userId, int walletId);
    }
}



