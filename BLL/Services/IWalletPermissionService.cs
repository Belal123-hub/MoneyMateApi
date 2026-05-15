namespace BLL.Services
{
    public interface IWalletPermissionService
    {
        Task<bool> IsOwnerAsync(int userId, int walletId);
        Task<string?> GetMyRoleStringAsync(int userId, int walletId);
        Task EnsureCanViewWalletAsync(int userId, int walletId);
        Task EnsureCanEditTransactionsAsync(int userId, int walletId);
        Task EnsureWalletAdminAsync(int userId, int walletId);
        Task EnsureOwnerAsync(int userId, int walletId);
    }
}
