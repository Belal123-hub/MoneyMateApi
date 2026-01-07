using BLL.Services;
using DTO.CategoryLimit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/limits")]
    [ApiController]
    [Authorize]
    public class CategoryLimitsController : ControllerBase
    {
        private readonly ICategoryLimitService _categoryLimitService;
        private readonly ILogger<CategoryLimitsController> _logger;

        public CategoryLimitsController(
            ICategoryLimitService categoryLimitService,
            ILogger<CategoryLimitsController> logger)
        {
            _categoryLimitService = categoryLimitService;
            _logger = logger;
        }

        /// <summary>
        /// Set or update category limit
        /// </summary>
        [HttpPut("{categoryId}")]
        [SwaggerOperation(Summary = "Set or update category monthly limit.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Limit set.", typeof(CategoryLimitResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SetLimit(int categoryId, [FromBody] CategoryLimitUpdate request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var limit = await _categoryLimitService.SetLimitAsync(userId, categoryId, request.MonthlyLimit);
                return Ok(limit);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting category limit");
                return Problem("An error occurred while setting category limit");
            }
        }

        /// <summary>
        /// Delete category limit
        /// </summary>
        [HttpDelete("{categoryId}")]
        [SwaggerOperation(Summary = "Delete category limit.")]
        [SwaggerResponse(StatusCodes.Status204NoContent, "Limit deleted.")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteLimit(int categoryId)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _categoryLimitService.DeleteLimitAsync(userId, categoryId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting category limit");
                return Problem("An error occurred while deleting category limit");
            }
        }

        /// <summary>
        /// Get all category limits with spending overview
        /// </summary>
        [HttpGet]
        [SwaggerOperation(Summary = "Get all category limits with monthly spending.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<CategoryLimitOverviewItem>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetLimitsOverview()
        {
            try
            {
                var userId = GetCurrentUserId();
                var limits = await _categoryLimitService.GetAllCategoryLimitsWithSpentAsync(userId);
                return Ok(limits);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting category limits overview");
                return Problem("An error occurred while retrieving category limits");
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