using BLL.Services;
using DTO.Goal;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/goals")]
    [ApiController]
    [Authorize]
    public class GoalsController : ControllerBase
    {
        private readonly IGoalService _goalService;
        private readonly ILogger<GoalsController> _logger;

        public GoalsController(
            IGoalService goalService,
            ILogger<GoalsController> logger)
        {
            _goalService = goalService;
            _logger = logger;
        }

        /// <summary>
        /// Get all goals for the current user
        /// </summary>
        [HttpGet]
        [SwaggerOperation(Summary = "Get all user goals.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<GoalResponse>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetGoals()
        {
            try
            {
                var userId = GetCurrentUserId();
                var goals = await _goalService.GetUserGoalsAsync(userId);
                return Ok(goals);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting goals");
                return Problem("An error occurred while retrieving goals");
            }
        }

        /// <summary>
        /// Get a specific goal
        /// </summary>
        [HttpGet("{goalId}")]
        [SwaggerOperation(Summary = "Get specific goal.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(GoalResponse))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetGoal(int goalId)
        {
            try
            {
                var userId = GetCurrentUserId();
                var goal = await _goalService.GetGoalAsync(userId, goalId);
                return Ok(goal);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting goal");
                return Problem("An error occurred while retrieving goal");
            }
        }

        /// <summary>
        /// Create a new goal
        /// </summary>
        [HttpPost]
        [SwaggerOperation(Summary = "Create a new goal.")]
        [SwaggerResponse(StatusCodes.Status201Created, "Goal created.", typeof(GoalResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> CreateGoal([FromBody] GoalCreate request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var goal = await _goalService.CreateGoalAsync(userId, request);
                return CreatedAtAction(nameof(GetGoal), new { goalId = goal.Id }, goal);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating goal");
                return Problem("An error occurred while creating goal");
            }
        }

        /// <summary>
        /// Update a goal
        /// </summary>
        [HttpPut("{goalId}")]
        [SwaggerOperation(Summary = "Update goal.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Goal updated.", typeof(GoalResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateGoal(int goalId, [FromBody] GoalUpdate request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var goal = await _goalService.UpdateGoalAsync(userId, goalId, request);
                return Ok(goal);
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
                _logger.LogError(ex, "Error updating goal");
                return Problem("An error occurred while updating goal");
            }
        }

        /// <summary>
        /// Delete a goal
        /// </summary>
        [HttpDelete("{goalId}")]
        [SwaggerOperation(Summary = "Delete goal.")]
        [SwaggerResponse(StatusCodes.Status204NoContent, "Goal deleted.")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteGoal(int goalId)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _goalService.DeleteGoalAsync(userId, goalId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting goal");
                return Problem("An error occurred while deleting goal");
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
