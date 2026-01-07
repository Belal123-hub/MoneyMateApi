using BLL.Services;
using DTO.Tag;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Collections.Generic;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/tags")]
    [ApiController]
    [Authorize]
    public class TagsController : ControllerBase
    {
        private readonly ITagService _tagService;
        private readonly ILogger<TagsController> _logger;

        public TagsController(
            ITagService tagService,
            ILogger<TagsController> logger)
        {
            _tagService = tagService;
            _logger = logger;
        }

        /// <summary>
        /// Create a new tag
        /// </summary>
        [HttpPost]
        [SwaggerOperation(Summary = "Create a new tag.")]
        [SwaggerResponse(StatusCodes.Status201Created, "Tag created.", typeof(TagResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> CreateTag([FromBody] TagCreate request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var tag = await _tagService.CreateTagAsync(userId, request);
                return CreatedAtAction(nameof(GetUserTags), new { }, tag);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating tag");
                return Problem("An error occurred while creating tag");
            }
        }

        /// <summary>
        /// Get all user's tags
        /// </summary>
        [HttpGet]
        [SwaggerOperation(Summary = "Get all user's tags.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<TagResponse>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetUserTags()
        {
            try
            {
                var userId = GetCurrentUserId();
                var tags = await _tagService.GetUserTagsAsync(userId);
                return Ok(tags);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user tags");
                return Problem("An error occurred while retrieving tags");
            }
        }

        /// <summary>
        /// Delete a tag
        /// </summary>
        [HttpDelete("{tagId}")]
        [SwaggerOperation(Summary = "Delete tag.")]
        [SwaggerResponse(StatusCodes.Status204NoContent, "Tag deleted.")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteTag(int tagId)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _tagService.DeleteTagAsync(userId, tagId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting tag");
                return Problem("An error occurred while deleting tag");
            }
        }

        /// <summary>
        /// Gets the current user ID from JWT token claims
        /// </summary>
        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("Id")?.Value
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
                throw new UnauthorizedAccessException("Unable to identify user from token");

            return userId;
        }
    }
}