using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Wallet
{
    public class ShareWalletRequest
    {
        [Required]
        [EmailAddress]
        [JsonPropertyName("user_email")]
        public string UserEmail { get; set; } = string.Empty;

        /// <summary>"editor" or "viewer" (admin via PUT members only)</summary>
        [Required]
        [JsonPropertyName("role")]
        public string Role { get; set; } = "viewer";
    }
}
