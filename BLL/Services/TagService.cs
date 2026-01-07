using DAL.Data;
using DTO.Tag;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BLL.Services
{
    public class TagService : ITagService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<TagService> _logger;

        public TagService(
            ApplicationDbContext context,
            ILogger<TagService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<TagResponse> CreateTagAsync(int userId, TagCreate request)
        {
            // Check for duplicate tag names (case-insensitive)
            var existingTag = await _context.Tags
                .FirstOrDefaultAsync(t => t.UserId == userId &&
                                         t.Name.ToLower() == request.Name.Trim().ToLower() &&
                                         t.IsActive);

            if (existingTag != null)
                throw new ArgumentException($"Tag with name '{request.Name}' already exists");

            var tag = new Tag
            {
                Name = request.Name.Trim(),
                UserId = userId,
                CreateDateTime = DateTime.UtcNow,
                ModifyDateTime = DateTime.UtcNow,
                IsActive = true
            };

            _context.Tags.Add(tag);
            await _context.SaveChangesAsync();

            return MapToTagResponse(tag);
        }

        public async Task<List<TagResponse>> GetUserTagsAsync(int userId)
        {
            var tags = await _context.Tags
                .Where(t => t.UserId == userId && t.IsActive)
                .OrderBy(t => t.Name)
                .ToListAsync();

            return tags.Select(MapToTagResponse).ToList();
        }

        public async Task DeleteTagAsync(int userId, int tagId)
        {
            var tag = await _context.Tags
                .FirstOrDefaultAsync(t => t.Id == tagId && t.UserId == userId && t.IsActive);

            if (tag == null)
                throw new KeyNotFoundException("Tag not found");

            // Soft delete
            tag.IsActive = false;
            tag.DeleteDateTime = DateTime.UtcNow;
            tag.ModifyDateTime = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }

        private TagResponse MapToTagResponse(Tag tag)
        {
            return new TagResponse
            {
                Id = tag.Id,
                Name = tag.Name,
                UserId = tag.UserId
            };
        }
    }
}