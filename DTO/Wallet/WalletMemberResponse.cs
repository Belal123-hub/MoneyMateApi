using System.Text.Json.Serialization;

namespace DTO.Wallet
{
    public class WalletMemberResponse
    {
        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [JsonPropertyName("user_email")]
        public string UserEmail { get; set; } = string.Empty;

        [JsonPropertyName("user_name")]
        public string UserName { get; set; } = string.Empty;

        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("joined_at")]
        public DateTime JoinedAt { get; set; }
    }
}
