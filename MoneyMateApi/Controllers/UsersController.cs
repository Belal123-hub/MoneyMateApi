using BLL.Services;
using DTO.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/users")]
    [ApiController]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILogger<UsersController> _logger;

        public UsersController(IUserService userService, ILogger<UsersController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        /// <summary>
        /// Gets the current authenticated user's information
        /// </summary>
        [HttpGet("me")]
        [SwaggerOperation(Summary = "Get current user information.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(UserResponse))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetCurrentUser()
        {
            try
            {
                var userId = GetCurrentUserId();
                var user = await _userService.GetCurrentUserAsync(userId);
                return Ok(user);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user");
                return Problem("An error occurred while retrieving user information");
            }
        }

        /// <summary>
        /// Gets detailed information about the current authenticated user including statistics
        /// </summary>
        [HttpGet("me/detailed")]
        [SwaggerOperation(Summary = "Get detailed current user information with statistics.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(UserDetailedResponse))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetCurrentUserDetailed()
        {
            try
            {
                var userId = GetCurrentUserId();
                var userDetailed = await _userService.GetCurrentUserDetailedAsync(userId);
                return Ok(userDetailed);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting detailed user information");
                return Problem("An error occurred while retrieving detailed user information");
            }
        }

        /// <summary>
        /// Updates the current authenticated user's profile
        /// </summary>
        [HttpPut("me")]
        [SwaggerOperation(Summary = "Update current user profile.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(UserResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateCurrentUser([FromBody] UserUpdateRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var userId = GetCurrentUserId();
                var user = await _userService.UpdateUserAsync(userId, request);
                return Ok(user);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user");
                return Problem("An error occurred while updating user information");
            }
        }

        /// <summary>
        /// Uploads an avatar image for the current authenticated user
        /// </summary>
        [HttpPost("me/avatar")]
        [Consumes("multipart/form-data")]
        [SwaggerOperation(Summary = "Upload avatar image for current user.")]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UploadAvatar(IFormFile file)  // REMOVE [FromForm(Name = "file")]
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("No file uploaded");
            }

            // Validate file size (max 5MB)
            if (file.Length > 5 * 1024 * 1024)
            {
                return BadRequest("File size cannot exceed 5MB");
            }

            // Validate file extension
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(fileExtension))
            {
                return BadRequest($"Allowed file extensions: {string.Join(", ", allowedExtensions)}");
            }

            try
            {
                var userId = GetCurrentUserId();
                using (var stream = file.OpenReadStream())
                {
                    var user = await _userService.UploadAvatarAsync(userId, stream, file.FileName);
                    return Ok(user);
                }
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading avatar");
                return Problem("An error occurred while uploading avatar");
            }
        }

        /// <summary>
        /// Deletes the avatar image for the current authenticated user
        /// </summary>
        [HttpDelete("me/avatar")]
        [SwaggerOperation(Summary = "Delete avatar image for current user.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(UserResponse))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteAvatar()
        {
            try
            {
                var userId = GetCurrentUserId();
                var user = await _userService.DeleteAvatarAsync(userId);
                return Ok(user);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting avatar");
                return Problem("An error occurred while deleting avatar");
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
            {
                throw new UnauthorizedAccessException("Unable to identify user from token");
            }

            return userId;
        }
    }
}

