using DTO.Category;
using DTO.Goal;
using DTO.SavingsGoal;
using DTO.Tag;
using DTO.Transaction;
using DTO.Wallet;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DTO.Sync
{
    public class SyncPushRequest
    {
        [JsonPropertyName("operations")]
        public List<SyncOperationRequest> Operations { get; set; } = new();
    }

    public class SyncOperationRequest
    {
        [JsonPropertyName("resourceType")]
        public string ResourceType { get; set; } = string.Empty;

        [JsonPropertyName("operationType")]
        public string OperationType { get; set; } = string.Empty;

        [JsonPropertyName("resourceId")]
        public int ResourceId { get; set; }

        // New preferred shape: raw JSON object for resource content.
        [JsonPropertyName("resource")]
        public JsonElement? Resource { get; set; }

        // Backward-compatible shape used by current Android app:
        // payload is a JSON string representation of the resource object.
        [JsonPropertyName("payload")]
        public string? Payload { get; set; }
    }

    public class SyncOperationResult
    {
        [JsonPropertyName("resource_type")]
        public string ResourceType { get; set; } = string.Empty;

        [JsonPropertyName("operation_type")]
        public string OperationType { get; set; } = string.Empty;

        [JsonPropertyName("resource_id")]
        public int ResourceId { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }

    public class SyncPushResponse
    {
        [JsonPropertyName("server_timestamp")]
        public long ServerTimestamp { get; set; }

        [JsonPropertyName("results")]
        public List<SyncOperationResult> Results { get; set; } = new();

        [JsonPropertyName("transactions")]
        public List<TransactionResponse> Transactions { get; set; } = new();

        [JsonPropertyName("wallets")]
        public List<WalletResponse> Wallets { get; set; } = new();

        [JsonPropertyName("wallet_members")]
        public List<WalletMemberSyncResponse> WalletMembers { get; set; } = new();

        [JsonPropertyName("goals")]
        public List<GoalResponse> Goals { get; set; } = new();

        [JsonPropertyName("categories")]
        public List<CategoryResponse> Categories { get; set; } = new();

        [JsonPropertyName("tags")]
        public List<TagResponse> Tags { get; set; } = new();

        /// <summary>
        /// Present after a successful sync batch that included at least one successful transaction operation.
        /// Same shape as GET /api/savings_goals/current (UTC "current" month row after recalculation).
        /// </summary>
        [JsonPropertyName("current_savings_goal")]
        public SavingsGoalResponse? CurrentSavingsGoal { get; set; }
    }

    public class SyncChangesResponse
    {
        [JsonPropertyName("transactions")]
        public List<TransactionResponse> Transactions { get; set; } = new();

        [JsonPropertyName("wallets")]
        public List<WalletResponse> Wallets { get; set; } = new();

        [JsonPropertyName("wallet_members")]
        public List<WalletMemberSyncResponse> WalletMembers { get; set; } = new();

        [JsonPropertyName("goals")]
        public List<GoalResponse> Goals { get; set; } = new();

        [JsonPropertyName("categories")]
        public List<CategoryResponse> Categories { get; set; } = new();

        [JsonPropertyName("tags")]
        public List<TagResponse> Tags { get; set; } = new();

        [JsonPropertyName("server_timestamp")]
        public long ServerTimestamp { get; set; }
    }
}
