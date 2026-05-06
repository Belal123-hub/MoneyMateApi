using BLL.Services;
using DTO.Category;
using DTO.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/categories")]
    [ApiController]
    [Authorize]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;
        private readonly ILogger<CategoriesController> _logger;

        public CategoriesController(
            ICategoryService categoryService,
            ILogger<CategoriesController> logger)
        {
            _categoryService = categoryService;
            _logger = logger;
        }

        /// <summary>
        /// Get all categories accessible to the user
        /// </summary>
        [HttpGet]
        [SwaggerOperation(Summary = "Get all categories (system + user-specific).")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<CategoryResponse>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetCategories()
        {
            try
            {
                var userId = GetCurrentUserId();
                var categories = await _categoryService.GetUserCategoriesAsync(userId);
                return Ok(categories);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting categories");
                return Problem("An error occurred while retrieving categories");
            }
        }

        /// <summary>
        /// Get income categories
        /// </summary>
        [HttpGet("income")]
        [SwaggerOperation(Summary = "Get income categories.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<CategoryResponse>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetIncomeCategories()
        {
            try
            {
                var userId = GetCurrentUserId();
                var categories = await _categoryService.GetCategoriesByTypeAsync(userId, TransactionType.INCOME);
                return Ok(categories);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting income categories");
                return Problem("An error occurred while retrieving income categories");
            }
        }

        /// <summary>
        /// Get expense categories
        /// </summary>
        [HttpGet("expense")]
        [SwaggerOperation(Summary = "Get expense categories.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<CategoryResponse>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetExpenseCategories()
        {
            try
            {
                var userId = GetCurrentUserId();
                var categories = await _categoryService.GetCategoriesByTypeAsync(userId, TransactionType.EXPENSE);
                return Ok(categories);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting expense categories");
                return Problem("An error occurred while retrieving expense categories");
            }
        }

        /// <summary>
        /// Get categories by type (INCOME/EXPENSE) - Legacy endpoint
        /// </summary>
        [HttpGet("by-type/{type}")]
        [SwaggerOperation(Summary = "Get categories by type.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<CategoryResponse>))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetCategoriesByType(TransactionType type)
        {
            if (type == TransactionType.TRANSFER)
                return BadRequest("TRANSFER categories are system-only and not returned by this endpoint");

            try
            {
                var userId = GetCurrentUserId();
                var categories = await _categoryService.GetCategoriesByTypeAsync(userId, type);
                return Ok(categories);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting categories by type");
                return Problem("An error occurred while retrieving categories");
            }
        }

        /// <summary>
        /// Get a specific category
        /// </summary>
        [HttpGet("{categoryId}")]
        [SwaggerOperation(Summary = "Get specific category.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(CategoryResponse))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetCategory(int categoryId)
        {
            try
            {
                var userId = GetCurrentUserId();
                var category = await _categoryService.GetCategoryAsync(userId, categoryId);
                return Ok(category);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting category");
                return Problem("An error occurred while retrieving category");
            }
        }

        /// <summary>
        /// Create a new custom category
        /// </summary>
        [HttpPost]
        [SwaggerOperation(Summary = "Create custom category.")]
        [SwaggerResponse(StatusCodes.Status201Created, "Category created.", typeof(CategoryResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> CreateCategory([FromBody] CategoryCreate request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var category = await _categoryService.CreateCategoryAsync(userId, request);
                return CreatedAtAction(nameof(GetCategory), new { categoryId = category.Id }, category);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating category");
                return Problem("An error occurred while creating category");
            }
        }

        /// <summary>
        /// Update a category
        /// </summary>
        [HttpPut("{categoryId}")]
        [SwaggerOperation(Summary = "Update category.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Category updated.", typeof(CategoryResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateCategory(int categoryId, [FromBody] CategoryUpdate request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var category = await _categoryService.UpdateCategoryAsync(userId, categoryId, request);
                return Ok(category);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating category");
                return Problem("An error occurred while updating category");
            }
        }

        /// <summary>
        /// Delete a category
        /// </summary>
        [HttpDelete("{categoryId}")]
        [SwaggerOperation(Summary = "Delete category.")]
        [SwaggerResponse(StatusCodes.Status204NoContent, "Category deleted.")]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteCategory(int categoryId)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _categoryService.DeleteCategoryAsync(userId, categoryId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting category");
                return Problem("An error occurred while deleting category");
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