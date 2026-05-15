using System.Text.Json.Serialization;

namespace DTO.Sync
{
    public class WalletMemberSyncResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("wallet_id")]
        public int WalletId { get; set; }

        [JsonPropertyName("user_id")]
        public int UserId { get; set; }

        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("joined_at")]
        public DateTime JoinedAt { get; set; }

        [JsonPropertyName("is_active")]
        public bool IsActive { get; set; }

        [JsonPropertyName("modify_date_time")]
        public DateTime ModifyDateTime { get; set; }
    }
}
