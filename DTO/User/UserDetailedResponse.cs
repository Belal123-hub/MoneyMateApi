namespace DTO.User
{
    /// <summary>
    /// Detailed response DTO containing user information and statistics
    /// </summary>
    public class UserDetailedResponse
    {
        public UserResponse User { get; set; } = null!;
        public UserStatsDto Stats { get; set; } = null!;
    }
}



