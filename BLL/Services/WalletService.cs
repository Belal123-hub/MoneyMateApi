using DAL.Data;
using DTO.Wallet;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BLL.Services
{
    /// <summary>
    /// Service for wallet management operations
    /// </summary>
    public class WalletService : IWalletService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IWalletPermissionService _permissions;

        public WalletService(
            ApplicationDbContext context,
            UserManager<User> userManager,
            IWalletPermissionService permissions)
        {
            _context = context;
            _userManager = userManager;
            _permissions = permissions;
        }

        public async Task<WalletTotalBalanceResponse> GetUserTotalBalanceAsync(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
                throw new KeyNotFoundException($"User with id {userId} not found");

            var accessibleIds = await BuildAccessibleWalletIdsAsync(userId);
            var wallets = await _context.Wallets
                .Where(w => accessibleIds.Contains(w.Id) && w.DeleteDateTime == null)
                .ToListAsync();

            var defaultCurrency = user.DefaultCurrency ?? "USD";
            var totalBalance = 0.00m;
            var breakdown = new Dictionary<string, decimal>();

            foreach (var wallet in wallets)
            {
                var exchangeRate = await GetExchangeRateAsync(wallet.Currency, defaultCurrency);
                var convertedBalance = wallet.Balance * exchangeRate;
                totalBalance += convertedBalance;

                if (!breakdown.ContainsKey(wallet.Currency))
                    breakdown[wallet.Currency] = 0;
                breakdown[wallet.Currency] += wallet.Balance;
            }

            return new WalletTotalBalanceResponse
            {
                TotalBalance = totalBalance,
                Currency = defaultCurrency,
                WalletsCount = wallets.Count,
                Breakdown = breakdown
            };
        }

        public async Task<WalletResponse> CreateWalletAsync(int userId, WalletCreate request)
        {
            var existing = await _context.Wallets
                .FirstOrDefaultAsync(w => w.UserId == userId && w.Name == request.Name && w.DeleteDateTime == null);

            if (existing != null)
                throw new ArgumentException($"Wallet with name '{request.Name}' already exists");

            var wallet = new Wallet
            {
                Name = request.Name,
                Currency = request.Currency,
                WalletType = request.WalletType,
                CardNumber = request.CardNumber,
                Color = request.Color,
                Balance = request.Balance,
                UserId = userId,
                CreateDateTime = DateTime.UtcNow,
                ModifyDateTime = DateTime.UtcNow
            };

            _context.Wallets.Add(wallet);
            await _context.SaveChangesAsync();

            return await MapToWalletResponseAsync(wallet, userId);
        }

        public async Task<IReadOnlyCollection<int>> GetAccessibleWalletIdsAsync(int userId)
        {
            return await BuildAccessibleWalletIdsAsync(userId);
        }

        public async Task<List<WalletResponse>> GetWalletsAsync(int userId)
        {
            var accessibleIds = await BuildAccessibleWalletIdsAsync(userId);
            var wallets = await _context.Wallets
                .Where(w => accessibleIds.Contains(w.Id) && w.DeleteDateTime == null)
                .OrderByDescending(w => w.CreateDateTime)
                .ToListAsync();

            var list = new List<WalletResponse>();
            foreach (var w in wallets)
                list.Add(await MapToWalletResponseAsync(w, userId));
            return list;
        }

        public async Task<WalletResponse> GetWalletAsync(int userId, int walletId)
        {
            await _permissions.EnsureCanViewWalletAsync(userId, walletId);
            var wallet = await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == walletId && w.DeleteDateTime == null);

            if (wallet == null)
                throw new KeyNotFoundException($"Wallet with id {walletId} not found");

            return await MapToWalletResponseAsync(wallet, userId);
        }

        public async Task<decimal> GetWalletBalanceAsync(int userId, int walletId)
        {
            var w = await GetWalletAsync(userId, walletId);
            return w.Balance;
        }

        public async Task<WalletResponse> UpdateWalletAsync(int userId, int walletId, WalletUpdate request)
        {
            await _permissions.EnsureWalletAdminAsync(userId, walletId);
            var wallet = await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == walletId && w.DeleteDateTime == null);

            if (wallet == null)
                throw new KeyNotFoundException($"Wallet with id {walletId} not found");

            var ownerId = wallet.UserId;

            if (!string.IsNullOrWhiteSpace(request.Name) && request.Name != wallet.Name)
            {
                var existingWallet = await _context.Wallets
                    .FirstOrDefaultAsync(w => w.UserId == ownerId && w.Name == request.Name && w.Id != walletId && w.DeleteDateTime == null);

                if (existingWallet != null)
                    throw new ArgumentException($"Wallet with name '{request.Name}' already exists");
                wallet.Name = request.Name;
            }

            if (!string.IsNullOrWhiteSpace(request.Currency))
            {
                if (request.Currency.Length != 3)
                    throw new ArgumentException("Currency must be a 3-letter code (e.g., USD, EUR)");
                wallet.Currency = request.Currency.ToUpperInvariant();
            }

            if (request.Balance.HasValue)
                wallet.Balance = request.Balance.Value;

            if (request.WalletType.HasValue)
                wallet.WalletType = request.WalletType.Value;

            if (request.CardNumber != null)
                wallet.CardNumber = request.CardNumber;

            if (!string.IsNullOrWhiteSpace(request.Color))
                wallet.Color = request.Color;

            wallet.ModifyDateTime = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return await MapToWalletResponseAsync(wallet, userId);
        }

        public async Task DeleteWalletAsync(int userId, int walletId)
        {
            await _permissions.EnsureOwnerAsync(userId, walletId);
            var wallet = await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == walletId && w.UserId == userId && w.DeleteDateTime == null);

            if (wallet == null)
                throw new KeyNotFoundException($"Wallet with id {walletId} not found");

            wallet.DeleteDateTime = DateTime.UtcNow;
            wallet.ModifyDateTime = DateTime.UtcNow;

            var members = await _context.WalletMembers.Where(m => m.WalletId == walletId && m.IsActive).ToListAsync();
            foreach (var m in members)
            {
                m.IsActive = false;
                m.ModifyDateTime = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
        }

        public async Task ShareWalletAsync(int userId, int walletId, ShareWalletRequest request)
        {
            await _permissions.EnsureOwnerAsync(userId, walletId);
            var wallet = await _context.Wallets.FirstOrDefaultAsync(w => w.Id == walletId && w.DeleteDateTime == null);
            if (wallet == null)
                throw new KeyNotFoundException($"Wallet with id {walletId} not found");

            var target = await _userManager.FindByEmailAsync(request.UserEmail.Trim());
            if (target == null)
                throw new KeyNotFoundException("User with that email was not found.");

            if (target.Id == userId)
                throw new ArgumentException("You cannot share a wallet with yourself.");

            if (target.Id == wallet.UserId)
                throw new ArgumentException("The owner already has full access.");

            var roleLower = (request.Role ?? "viewer").Trim().ToLowerInvariant();
            if (roleLower is not ("editor" or "viewer"))
                throw new ArgumentException("Role must be 'editor' or 'viewer' when sharing.");

            var now = DateTime.UtcNow;
            var existing = await _context.WalletMembers.FirstOrDefaultAsync(m => m.WalletId == walletId && m.UserId == target.Id);
            if (existing != null)
            {
                existing.Role = roleLower;
                existing.IsActive = true;
                existing.JoinedAt = now;
                existing.ModifyDateTime = now;
            }
            else
            {
                _context.WalletMembers.Add(new WalletMember
                {
                    WalletId = walletId,
                    UserId = target.Id,
                    Role = roleLower,
                    JoinedAt = now,
                    ModifyDateTime = now,
                    IsActive = true
                });
            }

            await _context.SaveChangesAsync();
        }

        public async Task<List<WalletMemberResponse>> GetWalletMembersAsync(int userId, int walletId)
        {
            await _permissions.EnsureCanViewWalletAsync(userId, walletId);
            var members = await _context.WalletMembers
                .Include(m => m.User)
                .Where(m => m.WalletId == walletId && m.IsActive)
                .OrderBy(m => m.JoinedAt)
                .ToListAsync();

            return members.Select(m => new WalletMemberResponse
            {
                UserId = m.UserId,
                UserEmail = m.User?.Email ?? string.Empty,
                UserName = m.User?.FullName ?? m.User?.UserName ?? string.Empty,
                Role = m.Role,
                JoinedAt = m.JoinedAt
            }).ToList();
        }

        public async Task<WalletMemberResponse> UpdateWalletMemberRoleAsync(
            int actorUserId, int walletId, int memberUserId, UpdateWalletMemberRoleRequest request)
        {
            await _permissions.EnsureOwnerAsync(actorUserId, walletId);
            var wallet = await _context.Wallets.AsNoTracking().FirstOrDefaultAsync(w => w.Id == walletId && w.DeleteDateTime == null);
            if (wallet == null)
                throw new KeyNotFoundException($"Wallet with id {walletId} not found");

            if (memberUserId == wallet.UserId)
                throw new ArgumentException("Cannot change role of the wallet owner.");

            var roleLower = (request.Role ?? string.Empty).Trim().ToLowerInvariant();
            if (roleLower is not ("admin" or "editor" or "viewer"))
                throw new ArgumentException("Role must be 'admin', 'editor', or 'viewer'.");

            var member = await _context.WalletMembers
                .Include(m => m.User)
                .FirstOrDefaultAsync(m => m.WalletId == walletId && m.UserId == memberUserId);

            if (member == null)
                throw new KeyNotFoundException("Member not found for this wallet.");

            member.Role = roleLower;
            member.IsActive = true;
            member.ModifyDateTime = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return new WalletMemberResponse
            {
                UserId = member.UserId,
                UserEmail = member.User?.Email ?? string.Empty,
                UserName = member.User?.FullName ?? member.User?.UserName ?? string.Empty,
                Role = member.Role,
                JoinedAt = member.JoinedAt
            };
        }

        public async Task RemoveWalletMemberAsync(int actorUserId, int walletId, int memberUserId)
        {
            await _permissions.EnsureOwnerAsync(actorUserId, walletId);
            var wallet = await _context.Wallets.AsNoTracking().FirstOrDefaultAsync(w => w.Id == walletId && w.DeleteDateTime == null);
            if (wallet == null)
                throw new KeyNotFoundException($"Wallet with id {walletId} not found");

            if (memberUserId == wallet.UserId)
                throw new ArgumentException("Cannot remove the wallet owner.");

            var member = await _context.WalletMembers.FirstOrDefaultAsync(m => m.WalletId == walletId && m.UserId == memberUserId);
            if (member == null)
                return;

            member.IsActive = false;
            member.ModifyDateTime = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task<List<WalletResponse>> GetSharedWalletsAsync(int userId)
        {
            var ids = await _context.WalletMembers
                .Where(m => m.UserId == userId && m.IsActive)
                .Select(m => m.WalletId)
                .Distinct()
                .ToListAsync();

            var wallets = await _context.Wallets
                .Where(w => ids.Contains(w.Id) && w.DeleteDateTime == null)
                .OrderByDescending(w => w.CreateDateTime)
                .ToListAsync();

            var list = new List<WalletResponse>();
            foreach (var w in wallets)
                list.Add(await MapToWalletResponseAsync(w, userId));
            return list;
        }

        private async Task<HashSet<int>> BuildAccessibleWalletIdsAsync(int userId)
        {
            var owned = await _context.Wallets
                .Where(w => w.UserId == userId && w.DeleteDateTime == null)
                .Select(w => w.Id)
                .ToListAsync();

            var shared = await _context.WalletMembers
                .Where(m => m.UserId == userId && m.IsActive)
                .Select(m => m.WalletId)
                .ToListAsync();

            return owned.Concat(shared).ToHashSet();
        }

        private Task<decimal> GetExchangeRateAsync(string fromCurrency, string toCurrency)
        {
            if (fromCurrency == toCurrency)
                return Task.FromResult(1.0m);
            return Task.FromResult(1.0m);
        }

        private async Task<WalletResponse> MapToWalletResponseAsync(Wallet wallet, int viewerUserId)
        {
            var myRole = await _permissions.GetMyRoleStringAsync(viewerUserId, wallet.Id);
            var isShared = wallet.UserId != viewerUserId;

            return new WalletResponse
            {
                Id = wallet.Id,
                Name = wallet.Name,
                Currency = wallet.Currency,
                Balance = wallet.Balance,
                WalletType = wallet.WalletTypeString,
                CardNumber = wallet.CardNumber,
                Color = wallet.Color,
                UserId = wallet.UserId,
                OwnerUserId = wallet.UserId,
                IsShared = isShared,
                MyRole = myRole,
                CreatedAt = wallet.CreateDateTime
            };
        }
    }
}
