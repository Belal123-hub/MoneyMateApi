using System.ComponentModel.DataAnnotations;

namespace DTO.User
{
    /// <summary>
    /// Request DTO for updating user information
    /// </summary>
    public class UserUpdateRequest
    {
        [EmailAddress]
        public string? Email { get; set; }
        
        public string? FullName { get; set; }
        
        [Phone]
        public string? PhoneNumber { get; set; }
        
        public DateTime? BirthDate { get; set; }
        
        [StringLength(3)]
        public string? DefaultCurrency { get; set; }
        
        [MinLength(6)]
        public string? Password { get; set; }
    }
}



