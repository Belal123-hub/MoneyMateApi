using DAL.Data;
using DTO.Transaction;
using DTO.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BLL.Services
{
    public class TransactionService : ITransactionService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<TransactionService> _logger;
        private readonly IBudgetService _budgetService;
        private readonly IFinancialSummaryService _financialSummaryService;
        private readonly ISavingsGoalService _savingsGoalService;


        public TransactionService(
            ApplicationDbContext context,
            ILogger<TransactionService> logger,
            IBudgetService budgetService,
            IFinancialSummaryService financialSummaryService,
            ISavingsGoalService savingsGoalService)
        {
            _context = context;
            _logger = logger;
            _budgetService = budgetService;
            _financialSummaryService = financialSummaryService;
            _savingsGoalService = savingsGoalService;
        }

        public async Task<TransactionResponse> CreateTransactionAsync(int userId, TransactionCreate request)
        {
            _logger.LogInformation($"Creating transaction. UserId: {userId}, CategoryId: {request.CategoryId}, Type: {request.Type}");

            var wallet = await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == request.WalletId && w.UserId == userId);

            if (wallet == null)
                throw new KeyNotFoundException("Wallet not found or you don't have permission");

            // Debug: check what categories exist
            var allCategories = await _context.Categories.ToListAsync();
            _logger.LogInformation($"Total categories in DB: {allCategories.Count}");
            _logger.LogInformation($"Categories: {string.Join(", ", allCategories.Select(c => $"Id:{c.Id} Name:{c.Name} UserId:{c.UserId} IsActive:{c.IsActive}"))}");

            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == request.CategoryId &&
                                         c.IsActive &&
                                         (c.UserId == null || c.UserId == userId));

            if (category == null)
            {
                _logger.LogError($"Category not found. Id: {request.CategoryId}, UserId: {userId}");
                throw new KeyNotFoundException($"Category not found. Id: {request.CategoryId}");
            }

            _logger.LogInformation($"Found category: {category.Name}, Type: {category.Type}, UserId: {category.UserId}");

            if (request.Type != category.Type)
                throw new ArgumentException($"Transaction type must match category type. Category is {category.Type}");

            var transaction = new Transaction
            {
                Name = request.Name,
                Amount = request.Amount,
                Note = request.Note,
                Type = request.Type,
                TransactionDate = request.TransactionDate,
                WalletId = request.WalletId,
                CategoryId = request.CategoryId,
                UserId = userId,
                CreateDateTime = DateTime.UtcNow,
                ModifyDateTime = DateTime.UtcNow,
                IsActive = true
            };

            // Update wallet balance
            if (request.Type == TransactionType.INCOME)
            {
                wallet.Balance += request.Amount;
                // Record savings if it's a savings wallet
                await _savingsGoalService.RecordSavingsAsync(userId, request.Amount, request.WalletId);
            }
            else if (request.Type == TransactionType.EXPENSE)
            {
                if (wallet.Balance < request.Amount)
                    throw new InvalidOperationException("Insufficient balance");
                wallet.Balance -= request.Amount;
                await _budgetService.RecordExpenseAsync(userId, request.Amount);
            }

            await _financialSummaryService.UpdateMonthlySummaryAsync(
                userId,
                request.Amount,
                request.Type,
                request.WalletId);

            // Handle tags
            if (request.Tags.Any())
            {
                var tags = await _context.Tags
                    .Where(t => request.Tags.Contains(t.Id) && t.UserId == userId)
                    .ToListAsync();
                transaction.Tags = tags;
            }

            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();

            return MapToTransactionResponse(transaction);
        }

        public async Task<List<TransactionResponse>> GetWalletTransactionsAsync(int userId, int walletId, int limit = 10)
        {
            var wallet = await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == walletId && w.UserId == userId);

            if (wallet == null)
                throw new KeyNotFoundException("Wallet not found or you don't have permission");

            var transactions = await _context.Transactions
                .Include(t => t.Tags)
                .Where(t => t.WalletId == walletId && t.UserId == userId)
                .OrderByDescending(t => t.TransactionDate)
                .ThenByDescending(t => t.Id)
                .Take(limit)
                .ToListAsync();

            return transactions.Select(MapToTransactionResponse).ToList();
        }

        public async Task<List<TransactionResponse>> GetTransactionsByTagAsync(int userId, int tagId)
        {
            var transactions = await _context.Transactions
                .Include(t => t.Tags)
                .Where(t => t.UserId == userId && t.Tags.Any(tag => tag.Id == tagId))
                .OrderByDescending(t => t.TransactionDate)
                .ToListAsync();

            return transactions.Select(MapToTransactionResponse).ToList();
        }

        public async Task<List<TransactionResponse>> GetUserTransactionsAsync(int userId)
        {
            var transactions = await _context.Transactions
                .Include(t => t.Tags)
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.TransactionDate)
                .ToListAsync();

            return transactions.Select(MapToTransactionResponse).ToList();
        }

        public async Task DeleteTransactionAsync(int userId, int transactionId)
        {
            var transaction = await _context.Transactions
                .Include(t => t.Wallet)
                .FirstOrDefaultAsync(t => t.Id == transactionId && t.UserId == userId);

            if (transaction == null)
                throw new KeyNotFoundException("Transaction not found");

            var wallet = transaction.Wallet;

            // Reverse transaction effect on wallet balance
            if (transaction.Type == TransactionType.INCOME)
            {
                wallet.Balance = Math.Max(0, wallet.Balance - transaction.Amount);
            }
            else if (transaction.Type == TransactionType.EXPENSE)
            {
                wallet.Balance += transaction.Amount;
                await _budgetService.ReverseExpenseAsync(userId, transaction.Amount);
            }

            // For transfers, we'll handle separately in TransferFundsAsync
            if (transaction.Type == TransactionType.TRANSFER)
            {
                throw new InvalidOperationException("Transfer transactions should be handled through the transfer endpoint");
            }

            // Reverse financial summary
            await _financialSummaryService.UpdateMonthlySummaryAsync(
                userId,
                -transaction.Amount, // Negative amount to reverse
                transaction.Type,
                transaction.WalletId);

            _context.Transactions.Remove(transaction);
            await _context.SaveChangesAsync();
        }

        public async Task<TransferResponse> TransferFundsAsync(int userId, TransferCreate request)
        {
            if (request.SourceWalletId == request.DestinationWalletId)
                throw new ArgumentException("Cannot transfer to the same wallet");

            var sourceWallet = await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == request.SourceWalletId && w.UserId == userId);

            if (sourceWallet == null)
                throw new KeyNotFoundException("Source wallet not found");

            var destinationWallet = await _context.Wallets
                .FirstOrDefaultAsync(w => w.Id == request.DestinationWalletId && w.UserId == userId);

            if (destinationWallet == null)
                throw new KeyNotFoundException("Destination wallet not found");

            if (sourceWallet.Balance < request.Amount)
                throw new InvalidOperationException("Insufficient balance in source wallet");

            // Find transfer categories (system categories)
            var transferOutCategory = await _context.Categories
                .FirstOrDefaultAsync(c => c.Name == "Transfer Out" && c.UserId == null);

            var transferInCategory = await _context.Categories
                .FirstOrDefaultAsync(c => c.Name == "Transfer In" && c.UserId == null);

            if (transferOutCategory == null || transferInCategory == null)
                throw new InvalidOperationException("Transfer categories not found. Please seed default categories.");

            // For now, simple conversion (1:1) - can be enhanced later with currency service
            decimal convertedAmount = request.Amount;
            float exchangeRate = 1.0f;

            if (sourceWallet.Currency != destinationWallet.Currency)
            {
                // Placeholder for currency conversion
                // In real app, use a currency service
                convertedAmount = request.Amount; // Simple 1:1 for now
                exchangeRate = 1.0f; // Placeholder
            }

            var today = DateTime.UtcNow.Date;

            // Create source transaction (Transfer Out)
            var sourceTransaction = new Transaction
            {
                Name = "Transfer",
                Amount = request.Amount,
                Note = request.Note,
                Type = TransactionType.TRANSFER,
                TransactionDate = today,
                WalletId = sourceWallet.Id,
                CategoryId = transferOutCategory.Id,
                UserId = userId,
                CreateDateTime = DateTime.UtcNow,
                ModifyDateTime = DateTime.UtcNow,
                IsActive = true
            };

            // Create destination transaction (Transfer In)
            var destinationTransaction = new Transaction
            {
                Name = "Transfer",
                Amount = convertedAmount,
                Note = request.Note,
                Type = TransactionType.TRANSFER,
                TransactionDate = today,
                WalletId = destinationWallet.Id,
                CategoryId = transferInCategory.Id,
                UserId = userId,
                CreateDateTime = DateTime.UtcNow,
                ModifyDateTime = DateTime.UtcNow,
                IsActive = true
            };

            // Update balances
            sourceWallet.Balance -= request.Amount;
            destinationWallet.Balance += convertedAmount;

            _context.Transactions.Add(sourceTransaction);
            _context.Transactions.Add(destinationTransaction);
            await _context.SaveChangesAsync();

            return new TransferResponse
            {
                Message = "Transfer completed successfully",
                SourceTransaction = MapToTransactionResponse(sourceTransaction),
                DestinationTransaction = MapToTransactionResponse(destinationTransaction),
                ExchangeRate = exchangeRate,
                ConvertedAmount = (float)convertedAmount
            };
        }

        private TransactionResponse MapToTransactionResponse(Transaction transaction)
        {
            return new TransactionResponse
            {
                Id = transaction.Id,
                Name = transaction.Name,
                Amount = transaction.Amount,
                Note = transaction.Note,
                Type = transaction.Type,
                TransactionDate = transaction.TransactionDate,
                WalletId = transaction.WalletId,
                CategoryId = transaction.CategoryId,
                UserId = transaction.UserId,
                CreatedAt = transaction.CreateDateTime,
                Tags = transaction.Tags.Select(t => t.Name).ToList()
            };
        }
    }
}