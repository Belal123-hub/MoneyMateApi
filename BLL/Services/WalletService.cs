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

        public WalletService(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        /// <summary>
        /// Gets total balance across all user's wallets
        /// </summary>
        public async Task<WalletTotalBalanceResponse> GetUserTotalBalanceAsync(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new KeyNotFoundException($"User with id {userId} not found");
            }

            var wallets = await _context.Wallets
                .Where(w => w.UserId == userId && w.DeleteDateTime == null)
                .ToListAsync();

            var defaultCurrency = user.DefaultCurrency ?? "USD";
            var totalBalance = 0.00m;
            var breakdown = new Dictionary<string, decimal>();

            foreach (var wallet in wallets)
            {
                // For now, simple conversion (1:1) - can be enhanced with real currency service
                var exchangeRate = await GetExchangeRateAsync(wallet.Currency, defaultCurrency);
                var convertedBalance = wallet.Balance * exchangeRate;
                
                totalBalance += convertedBalance;

                if (!breakdown.ContainsKey(wallet.Currency))
                {
                    breakdown[wallet.Currency] = 0;
                }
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

        /// <summary>
        /// Creates a new wallet for the user
        /// </summary>
        public async Task<WalletResponse> CreateWalletAsync(int userId, WalletCreate request)
        {
            // Check for duplicate wallet name
            var existing = await _context.Wallets
                .FirstOrDefaultAsync(w => w.UserId == userId && w.Name == request.Name);

            if (existing != null)
                throw new ArgumentException($"Wallet with name '{request.Name}' already exists");

            // Create wallet entity
            var wallet = new Wallet
            {
                Name = request.Name,
                Currency = request.Currency,
                WalletType = request.WalletType, // This sets WalletTypeString via the setter
                CardNumber = request.CardNumber,
                Color = request.Color,
                Balance = request.Balance,
                UserId = userId,
                CreateDateTime = DateTime.UtcNow,
                ModifyDateTime = DateTime.UtcNow
            };

            _context.Wallets.Add(wallet);
            await _context.SaveChangesAsync();

            return MapToWalletResponse(wallet);
        }

        /// <summary>
        /// Gets all wallets for the user
        /// </summary>
        public async Task<List<WalletResponse>> GetWalletsAsync(int userId)
        {
            var wallets = await _context.Wallets
                .Where(w => w.UserId == userId && w.DeleteDateTime == null)
                .OrderByDescending(w => w.CreateDateTime)
                .ToListAsync();

            return wallets.Select(MapToWalletResponse).ToList();
        }

        /// <summary>
        /// Gets a specific wallet by ID
        /// </summary>
        public async Task<WalletResponse> GetWalletAsync(int userId, int walletId)
        {
            var wallet = await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == walletId && w.UserId == userId && w.DeleteDateTime == null);

            if (wallet == null)
            {
                throw new KeyNotFoundException($"Wallet with id {walletId} not found");
            }

            return MapToWalletResponse(wallet);
        }

        /// <summary>
        /// Gets wallet balance
        /// </summary>
        public async Task<decimal> GetWalletBalanceAsync(int userId, int walletId)
        {
            var wallet = await GetWalletAsync(userId, walletId);
            return wallet.Balance;
        }

        /// <summary>
        /// Updates an existing wallet
        /// </summary>
        public async Task<WalletResponse> UpdateWalletAsync(int userId, int walletId, WalletUpdate request)
        {
            var wallet = await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == walletId && w.UserId == userId && w.DeleteDateTime == null);

            if (wallet == null)
            {
                throw new KeyNotFoundException($"Wallet with id {walletId} not found");
            }

            // Validate wallet name uniqueness if name is being updated
            if (!string.IsNullOrWhiteSpace(request.Name) && request.Name != wallet.Name)
            {
                var existingWallet = await _context.Wallets
                    .FirstOrDefaultAsync(w => w.UserId == userId && w.Name == request.Name && w.Id != walletId && w.DeleteDateTime == null);
                
                if (existingWallet != null)
                {
                    throw new ArgumentException($"Wallet with name '{request.Name}' already exists");
                }
                wallet.Name = request.Name;
            }

            if (!string.IsNullOrWhiteSpace(request.Currency))
            {
                if (request.Currency.Length != 3)
                {
                    throw new ArgumentException("Currency must be a 3-letter code (e.g., USD, EUR)");
                }
                wallet.Currency = request.Currency.ToUpperInvariant();
            }

            if (request.Balance.HasValue)
            {
                wallet.Balance = request.Balance.Value;
            }

            if (request.WalletType.HasValue)
            {
                wallet.WalletType = request.WalletType.Value;
            }

            if (request.CardNumber != null)
            {
                wallet.CardNumber = request.CardNumber;
            }

            if (!string.IsNullOrWhiteSpace(request.Color))
            {
                wallet.Color = request.Color;
            }

            wallet.ModifyDateTime = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return MapToWalletResponse(wallet);
        }

        /// <summary>
        /// Deletes a wallet
        /// </summary>
        public async Task DeleteWalletAsync(int userId, int walletId)
        {
            var wallet = await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == walletId && w.UserId == userId && w.DeleteDateTime == null);

            if (wallet == null)
            {
                throw new KeyNotFoundException($"Wallet with id {walletId} not found");
            }

            // Soft delete - set DeleteDateTime
            wallet.DeleteDateTime = DateTime.UtcNow;
            wallet.ModifyDateTime = DateTime.UtcNow;

            // TODO: Delete associated transactions when Transaction entity is implemented
            // For now, we just soft delete the wallet

            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// Gets exchange rate between two currencies
        /// Placeholder implementation - returns 1.0 for now
        /// </summary>
        private Task<decimal> GetExchangeRateAsync(string fromCurrency, string toCurrency)
        {
            // TODO: Implement real currency conversion service
            // For now, return 1.0 (no conversion)
            if (fromCurrency == toCurrency)
            {
                return Task.FromResult(1.0m);
            }
            
            // Placeholder: simple conversion
            // In production, use a currency API like ExchangeRate-API or similar
            return Task.FromResult(1.0m);
        }

        /// <summary>
        /// Maps Wallet entity to WalletResponse DTO
        /// </summary>
        private WalletResponse MapToWalletResponse(Wallet wallet)
        {
            return new WalletResponse
            {
                Id = wallet.Id,
                Name = wallet.Name,
                Currency = wallet.Currency,
                Balance = wallet.Balance,
                WalletType = wallet.WalletTypeString, // Use the string property
                CardNumber = wallet.CardNumber,
                Color = wallet.Color,
                UserId = wallet.UserId,
                CreatedAt = wallet.CreateDateTime
            };
        }
    }
}



