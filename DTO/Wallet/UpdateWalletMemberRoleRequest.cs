using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace DTO.Wallet
{
    public class UpdateWalletMemberRoleRequest
    {
        [Required]
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;
    }
}
