using BLL.Services;
using DTO.Sync;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/sync")]
    [ApiController]
    [Authorize]
    public class SyncController : ControllerBase
    {
        private readonly ISyncService _syncService;
        private readonly ILogger<SyncController> _logger;

        public SyncController(ISyncService syncService, ILogger<SyncController> logger)
        {
            _syncService = syncService;
            _logger = logger;
        }

        /// <summary>
        /// Pushes offline operations from client to server.
        /// </summary>
        [HttpPost("push")]
        [SwaggerOperation(Summary = "Push offline changes to the server.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Sync push processed.", typeof(SyncPushResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> PushChanges([FromBody] SyncPushRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var result = await _syncService.PushChangesAsync(userId, request);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing sync push");
                return Problem("An error occurred while processing sync push");
            }
        }

        /// <summary>
        /// Gets all server changes since the provided timestamp.
        /// </summary>
        [HttpGet("changes")]
        [SwaggerOperation(Summary = "Get server changes since last sync timestamp.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Changes retrieved.", typeof(SyncChangesResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetChanges([FromQuery(Name = "last_sync")] long lastSync)
        {
            // Allow 0 for initial sync (means: fetch all available changes).
            if (lastSync < 0)
                return BadRequest("last_sync must be a Unix timestamp in seconds and cannot be negative");

            try
            {
                var userId = GetCurrentUserId();
                var result = await _syncService.GetChangesAsync(userId, lastSync);
                return Ok(result);
            }
            catch (ArgumentOutOfRangeException)
            {
                return BadRequest("last_sync is out of range");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting sync changes");
                return Problem("An error occurred while retrieving sync changes");
            }
        }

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
