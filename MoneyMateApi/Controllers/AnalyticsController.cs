using BLL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/analytics")]
    [ApiController]
    [Authorize]
    public class AnalyticsController : ControllerBase
    {
        private readonly IAnalyticsService _analyticsService;
        private readonly ILogger<AnalyticsController> _logger;

        public AnalyticsController(
            IAnalyticsService analyticsService,
            ILogger<AnalyticsController> logger)
        {
            _analyticsService = analyticsService;
            _logger = logger;
        }

        /// <summary>
        /// Get category summary for a period
        /// </summary>
        [HttpGet("category-summary")]
        [SwaggerOperation(Summary = "Get expenses and incomes by category for selected period.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(DTO.Analytics.PeriodSummary))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetCategorySummary(
            [FromQuery] DateTime startDate,
            [FromQuery] DateTime endDate)
        {
            try
            {
                var userId = GetCurrentUserId();
                var summary = await _analyticsService.GetCategorySummaryAsync(userId, startDate, endDate);
                return Ok(summary);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting category summary");
                return Problem("An error occurred while retrieving category summary");
            }
        }

        /// <summary>
        /// Get monthly comparison
        /// </summary>
        [HttpGet("monthly-comparison")]
        [SwaggerOperation(Summary = "Get category-wise comparison between selected month and previous month.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<DTO.Analytics.MonthlyComparison>))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetMonthlyComparison(
            [FromQuery] string month) // Format: YYYY-MM
        {
            try
            {
                var userId = GetCurrentUserId();
                var comparison = await _analyticsService.GetMonthlyComparisonAsync(userId, month);
                return Ok(comparison);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (FormatException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting monthly comparison");
                return Problem("An error occurred while retrieving monthly comparison");
            }
        }

        /// <summary>
        /// Get spending trends
        /// </summary>
        [HttpGet("spending-trends")]
        [SwaggerOperation(Summary = "Get spending trends over multiple months.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(DTO.Analytics.SpendingTrendsResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetSpendingTrends(
            [FromQuery] int months = 6)
        {
            try
            {
                if (months < 1 || months > 12)
                    return BadRequest("Months must be between 1 and 12");

                var userId = GetCurrentUserId();
                var trends = await _analyticsService.GetSpendingTrendsAsync(userId, months);
                return Ok(trends);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting spending trends");
                return Problem("An error occurred while retrieving spending trends");
            }
        }

        /// <summary>
        /// Get top categories for current month
        /// </summary>
        [HttpGet("top-categories/current-month")]
        [SwaggerOperation(Summary = "Get top spending categories for current month.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetTopCategoriesCurrentMonth()
        {
            try
            {
                var userId = GetCurrentUserId();
                var topCategories = await _analyticsService.GetTopCategoriesCurrentMonthAsync(userId);
                return Ok(topCategories);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting top categories");
                return Problem("An error occurred while retrieving top categories");
            }
        }

        /// <summary>
        /// Get average spending
        /// </summary>
        [HttpGet("average-spending")]
        [SwaggerOperation(Summary = "Get average spending by period.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.")]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetAverageSpending(
            [FromQuery] string period = "month") // day, month, year
        {
            try
            {
                if (period != "day" && period != "month" && period != "year")
                    return BadRequest("Period must be 'day', 'month', or 'year'");

                var userId = GetCurrentUserId();
                var averageSpending = await _analyticsService.GetAverageSpendingAsync(userId, period);
                return Ok(averageSpending);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting average spending");
                return Problem("An error occurred while retrieving average spending");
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