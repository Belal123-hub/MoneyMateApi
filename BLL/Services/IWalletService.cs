using DTO.Wallet;

namespace BLL.Services
{
    /// <summary>
    /// Service interface for wallet management operations
    /// </summary>
    public interface IWalletService
    {
        Task<WalletTotalBalanceResponse> GetUserTotalBalanceAsync(int userId);
        Task<WalletResponse> CreateWalletAsync(int userId, WalletCreate request);
        Task<List<WalletResponse>> GetWalletsAsync(int userId);
        Task<WalletResponse> GetWalletAsync(int userId, int walletId);
        Task<decimal> GetWalletBalanceAsync(int userId, int walletId);
        Task<WalletResponse> UpdateWalletAsync(int userId, int walletId, WalletUpdate request);
        Task DeleteWalletAsync(int userId, int walletId);

        Task ShareWalletAsync(int userId, int walletId, ShareWalletRequest request);
        Task<List<WalletMemberResponse>> GetWalletMembersAsync(int userId, int walletId);
        Task<WalletMemberResponse> UpdateWalletMemberRoleAsync(int actorUserId, int walletId, int memberUserId, UpdateWalletMemberRoleRequest request);
        Task RemoveWalletMemberAsync(int actorUserId, int walletId, int memberUserId);
        Task<List<WalletResponse>> GetSharedWalletsAsync(int userId);
        Task<IReadOnlyCollection<int>> GetAccessibleWalletIdsAsync(int userId);
    }
}
