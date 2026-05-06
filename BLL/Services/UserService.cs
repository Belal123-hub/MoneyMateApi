using DAL.Data;
using DTO.User;
using DTO.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BLL.Services
{
    /// <summary>
    /// Service for user management operations
    /// </summary>
    public class UserService : IUserService
    {
        private readonly UserManager<User> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IFileService _fileService;

        private readonly string[] AllowedAvatarExtensions = { "jpg", "jpeg", "png", "gif" };
        private const long MaxAvatarSizeInBytes = 5 * 1024 * 1024; // 5MB
        private const string AvatarFolderPath = "static/avatars";

        public UserService(
            UserManager<User> userManager,
            ApplicationDbContext context,
            IFileService fileService)
        {
            _userManager = userManager;
            _context = context;
            _fileService = fileService;
        }

        /// <summary>
        /// Gets the current user information
        /// </summary>
        public async Task<UserResponse> GetCurrentUserAsync(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new KeyNotFoundException($"User with id {userId} not found");
            }

            return MapToUserResponse(user);
        }

        /// <summary>
        /// Gets detailed user information with statistics
        /// </summary>
        public async Task<UserDetailedResponse> GetCurrentUserDetailedAsync(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new KeyNotFoundException($"User with id {userId} not found");
            }

            var stats = await GetUserStatsAsync(userId);

            return new UserDetailedResponse
            {
                User = MapToUserResponse(user),
                Stats = stats
            };
        }

        /// <summary>
        /// Updates the current user's profile
        /// </summary>
        public async Task<UserResponse> UpdateUserAsync(int userId, UserUpdateRequest request)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new KeyNotFoundException($"User with id {userId} not found");
            }

            // Validate email uniqueness if email is being updated
            if (!string.IsNullOrWhiteSpace(request.Email) && request.Email != user.Email)
            {
                var existingUser = await _userManager.FindByEmailAsync(request.Email);
                if (existingUser != null && existingUser.Id != userId)
                {
                    throw new ArgumentException("Email is already in use by another user");
                }
                user.Email = request.Email;
                user.UserName = request.Email; // Update username as well
            }

            // Update other fields
            if (!string.IsNullOrWhiteSpace(request.FullName))
            {
                user.FullName = request.FullName;
            }

            if (request.PhoneNumber != null)
            {
                user.PhoneNumber = request.PhoneNumber;
            }

            if (request.BirthDate.HasValue)
            {
                user.BirthDate = request.BirthDate;
            }

            if (!string.IsNullOrWhiteSpace(request.DefaultCurrency))
            {
                user.DefaultCurrency = request.DefaultCurrency.ToUpperInvariant();
            }

            // Update password if provided
            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var result = await _userManager.ResetPasswordAsync(user, token, request.Password);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException($"Failed to update password: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                }
            }

            user.ModifyDateTime = DateTime.UtcNow;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                throw new InvalidOperationException($"Failed to update user: {string.Join(", ", updateResult.Errors.Select(e => e.Description))}");
            }

            await _context.SaveChangesAsync();

            return MapToUserResponse(user);
        }

        /// <summary>
        /// Uploads an avatar for the current user
        /// </summary>
        public async Task<UserResponse> UploadAvatarAsync(int userId, Stream fileStream, string fileName)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new KeyNotFoundException($"User with id {userId} not found");
            }

            // Delete old avatar if exists
            if (!string.IsNullOrWhiteSpace(user.AvatarUrl))
            {
                await _fileService.DeleteFileAsync(user.AvatarUrl, AvatarFolderPath);
            }

            // Save new avatar
            var avatarUrl = await _fileService.SaveFileAsync(
                fileStream,
                fileName,
                AvatarFolderPath,
                AllowedAvatarExtensions,
                MaxAvatarSizeInBytes);

            user.AvatarUrl = avatarUrl;
            user.ModifyDateTime = DateTime.UtcNow;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                throw new InvalidOperationException($"Failed to update user avatar: {string.Join(", ", updateResult.Errors.Select(e => e.Description))}");
            }

            await _context.SaveChangesAsync();

            return MapToUserResponse(user);
        }

        /// <summary>
        /// Deletes the current user's avatar
        /// </summary>
        public async Task<UserResponse> DeleteAvatarAsync(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new KeyNotFoundException($"User with id {userId} not found");
            }

            if (!string.IsNullOrWhiteSpace(user.AvatarUrl))
            {
                await _fileService.DeleteFileAsync(user.AvatarUrl, AvatarFolderPath);
                user.AvatarUrl = null;
                user.ModifyDateTime = DateTime.UtcNow;

                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    throw new InvalidOperationException($"Failed to delete user avatar: {string.Join(", ", updateResult.Errors.Select(e => e.Description))}");
                }

                await _context.SaveChangesAsync();
            }

            return MapToUserResponse(user);
        }

        /// <summary>
        /// Gets user statistics
        /// </summary>
        private async Task<UserStatsDto> GetUserStatsAsync(int userId)
        {
            // Count wallets belonging to the user (exclude soft-deleted wallets)
            var walletCount = await _context.Wallets
                .CountAsync(w => w.UserId == userId && w.DeleteDateTime == null);

            // Get all transactions belonging to the user (exclude soft-deleted transactions)
            var transactions = await _context.Transactions
                .Where(t => t.UserId == userId && t.IsActive)
                .ToListAsync();

            // Count transactions by type
            var totalTransactions = transactions.Count;
            var expenseCount = transactions.Count(t => t.Type == TransactionType.EXPENSE);
            var incomeCount = transactions.Count(t => t.Type == TransactionType.INCOME);

            return new UserStatsDto
            {
                WalletCount = walletCount,
                TotalTransactions = totalTransactions,
                ExpenseCount = expenseCount,
                IncomeCount = incomeCount
            };
        }

        /// <summary>
        /// Maps User entity to UserResponse DTO
        /// </summary>
        private UserResponse MapToUserResponse(User user)
        {
            return new UserResponse
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,  // This can be null
                PhoneNumber = user.PhoneNumber,  // This can be null
                BirthDate = user.BirthDate,  // This can be null
                AvatarUrl = user.AvatarUrl,  // This can be null
                DefaultCurrency = string.IsNullOrEmpty(user.DefaultCurrency) ? "USD" : user.DefaultCurrency,
                CreateDateTime = user.CreateDateTime
            };
        }
    }
}

