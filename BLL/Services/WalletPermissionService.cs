using DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace BLL.Services
{
    public class WalletPermissionService : IWalletPermissionService
    {
        private readonly ApplicationDbContext _context;

        public WalletPermissionService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> IsOwnerAsync(int userId, int walletId)
        {
            return await _context.Wallets.AnyAsync(w =>
                w.Id == walletId && w.UserId == userId && w.DeleteDateTime == null);
        }

        public async Task<string?> GetMyRoleStringAsync(int userId, int walletId)
        {
            var wallet = await _context.Wallets.AsNoTracking()
                .FirstOrDefaultAsync(w => w.Id == walletId && w.DeleteDateTime == null);
            if (wallet == null)
                return null;
            if (wallet.UserId == userId)
                return "admin";

            var member = await _context.WalletMembers.AsNoTracking()
                .FirstOrDefaultAsync(m => m.WalletId == walletId && m.UserId == userId && m.IsActive);
            return member?.Role;
        }

        public async Task EnsureCanViewWalletAsync(int userId, int walletId)
        {
            if (await GetMyRoleStringAsync(userId, walletId) == null)
                throw new UnauthorizedAccessException("You do not have access to this wallet.");
        }

        public async Task EnsureCanEditTransactionsAsync(int userId, int walletId)
        {
            var role = await GetMyRoleStringAsync(userId, walletId);
            if (role == null)
                throw new UnauthorizedAccessException("You do not have access to this wallet.");
            if (role == "viewer")
                throw new UnauthorizedAccessException("Viewers cannot create or modify transactions on this wallet.");
        }

        public async Task EnsureWalletAdminAsync(int userId, int walletId)
        {
            var role = await GetMyRoleStringAsync(userId, walletId);
            if (role == null)
                throw new UnauthorizedAccessException("You do not have access to this wallet.");
            if (role != "admin")
                throw new UnauthorizedAccessException("Only wallet admins can perform this action.");
        }

        public async Task EnsureOwnerAsync(int userId, int walletId)
        {
            if (!await IsOwnerAsync(userId, walletId))
                throw new UnauthorizedAccessException("Only the wallet owner can perform this action.");
        }
    }
}
