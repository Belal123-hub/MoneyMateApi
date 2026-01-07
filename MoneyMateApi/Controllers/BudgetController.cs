using BLL.Services;
using DTO.Budget;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/budget")]
    [ApiController]
    [Authorize]
    public class BudgetController : ControllerBase
    {
        private readonly IBudgetService _budgetService;
        private readonly ILogger<BudgetController> _logger;

        public BudgetController(
            IBudgetService budgetService,
            ILogger<BudgetController> logger)
        {
            _budgetService = budgetService;
            _logger = logger;
        }

        /// <summary>
        /// Get current month's budget
        /// </summary>
        [HttpGet("current")]
        [SwaggerOperation(Summary = "Get current month's budget.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(BudgetResponse))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetCurrentBudget()
        {
            try
            {
                var userId = GetCurrentUserId();
                var budget = await _budgetService.GetCurrentBudgetAsync(userId);
                return Ok(budget);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current budget");
                return Problem("An error occurred while retrieving budget");
            }
        }

        /// <summary>
        /// Update current budget limits
        /// </summary>
        [HttpPut("current")]
        [SwaggerOperation(Summary = "Update current budget limits.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Budget updated.", typeof(BudgetResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> UpdateBudget([FromBody] BudgetUpdate request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var budget = await _budgetService.UpdateBudgetAsync(userId, request);
                return Ok(budget);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating budget");
                return Problem("An error occurred while updating budget");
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