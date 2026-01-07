using BLL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/financial_summary")]
    [ApiController]
    [Authorize]
    public class FinancialSummaryController : ControllerBase
    {
        private readonly IFinancialSummaryService _financialSummaryService;
        private readonly ILogger<FinancialSummaryController> _logger;

        public FinancialSummaryController(
            IFinancialSummaryService financialSummaryService,
            ILogger<FinancialSummaryController> logger)
        {
            _financialSummaryService = financialSummaryService;
            _logger = logger;
        }

        /// <summary>
        /// Get current month's financial summary
        /// </summary>
        [HttpGet("current")]
        [SwaggerOperation(Summary = "Get current month's financial summary.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(DTO.FinancialSummary.FinancialSummaryResponse))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetCurrentSummary()
        {
            try
            {
                var userId = GetCurrentUserId();
                var summary = await _financialSummaryService.GetCurrentSummaryAsync(userId);
                return Ok(summary);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting financial summary");
                return Problem("An error occurred while retrieving financial summary");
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