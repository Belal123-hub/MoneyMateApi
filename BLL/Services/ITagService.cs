using DTO.Tag;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BLL.Services
{
    public interface ITagService
    {
        Task<TagResponse> CreateTagAsync(int userId, TagCreate request);
        Task<List<TagResponse>> GetUserTagsAsync(int userId);
        Task DeleteTagAsync(int userId, int tagId);
    }
}