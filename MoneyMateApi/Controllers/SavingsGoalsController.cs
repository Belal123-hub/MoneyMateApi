using BLL.Services;
using DTO.SavingsGoal;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/savings_goals")]
    [ApiController]
    [Authorize]
    public class SavingsGoalsController : ControllerBase
    {
        private readonly ISavingsGoalService _savingsGoalService;
        private readonly ILogger<SavingsGoalsController> _logger;

        public SavingsGoalsController(
            ISavingsGoalService savingsGoalService,
            ILogger<SavingsGoalsController> logger)
        {
            _savingsGoalService = savingsGoalService;
            _logger = logger;
        }

        /// <summary>
        /// Gets the current month's savings goal
        /// </summary>
        [HttpGet("current")]
        [SwaggerOperation(Summary = "Get current month's savings goal.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(SavingsGoalResponse))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetCurrentSavingsGoal()
        {
            try
            {
                var userId = GetCurrentUserId();
                var goal = await _savingsGoalService.GetCurrentSavingsGoalAsync(userId);
                return Ok(goal);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current savings goal");
                return Problem("An error occurred while retrieving savings goal");
            }
        }

        /// <summary>
        /// Updates the savings target for the current month
        /// </summary>
        [HttpPut("current")]
        [SwaggerOperation(Summary = "Update savings target for current month.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(SavingsGoalResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> UpdateSavingsTarget([FromBody] SavingsGoalUpdate request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var goal = await _savingsGoalService.UpdateSavingsTargetAsync(userId, request.TargetAmount);
                return Ok(goal);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating savings target");
                return Problem("An error occurred while updating savings target");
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
