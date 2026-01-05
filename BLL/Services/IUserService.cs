using DTO.User;

namespace BLL.Services
{
    /// <summary>
    /// Service interface for user management operations
    /// </summary>
    public interface IUserService
    {
        /// <summary>
        /// Gets the current user information
        /// </summary>
        Task<UserResponse> GetCurrentUserAsync(int userId);

        /// <summary>
        /// Gets detailed user information with statistics
        /// </summary>
        Task<UserDetailedResponse> GetCurrentUserDetailedAsync(int userId);

        /// <summary>
        /// Updates the current user's profile
        /// </summary>
        Task<UserResponse> UpdateUserAsync(int userId, UserUpdateRequest request);

        /// <summary>
        /// Uploads an avatar for the current user
        /// </summary>
        Task<UserResponse> UploadAvatarAsync(int userId, Stream fileStream, string fileName);

        /// <summary>
        /// Deletes the current user's avatar
        /// </summary>
        Task<UserResponse> DeleteAvatarAsync(int userId);
    }
}



