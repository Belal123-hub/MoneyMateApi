using DTO.Sync;

namespace BLL.Services
{
    public interface ISyncService
    {
        Task<SyncPushResponse> PushChangesAsync(int userId, SyncPushRequest request);
        Task<SyncChangesResponse> GetChangesAsync(int userId, long lastSyncUnixSeconds);
    }
}
