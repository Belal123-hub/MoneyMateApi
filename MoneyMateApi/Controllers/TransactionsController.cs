using BLL.Services;
using DTO.Transaction;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/transactions")]
    [ApiController]
    [Authorize]
    public class TransactionsController : ControllerBase
    {
        private readonly ITransactionService _transactionService;
        private readonly ILogger<TransactionsController> _logger;

        public TransactionsController(
            ITransactionService transactionService,
            ILogger<TransactionsController> logger)
        {
            _transactionService = transactionService;
            _logger = logger;
        }

        /// <summary>
        /// Creates a new transaction
        /// </summary>
        [HttpPost]
        [SwaggerOperation(Summary = "Create a new transaction.")]
        [SwaggerResponse(StatusCodes.Status201Created, "Transaction created.", typeof(TransactionResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CreateTransaction([FromBody] TransactionCreate request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var transaction = await _transactionService.CreateTransactionAsync(userId, request);
                return CreatedAtAction(nameof(GetUserTransactions), new { }, transaction);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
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
                _logger.LogError(ex, "Error creating transaction");
                return Problem("An error occurred while creating transaction");
            }
        }

        /// <summary>
        /// Gets transactions for a specific wallet
        /// </summary>
        [HttpGet("wallet/{walletId}")]
        [SwaggerOperation(Summary = "Get wallet transactions.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<TransactionResponse>))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetWalletTransactions(
            int walletId,
            [FromQuery] int limit = 10)
        {
            if (limit < 1 || limit > 100)
                return BadRequest("Limit must be between 1 and 100");

            try
            {
                var userId = GetCurrentUserId();
                var transactions = await _transactionService.GetWalletTransactionsAsync(userId, walletId, limit);
                return Ok(transactions);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting wallet transactions");
                return Problem("An error occurred while retrieving wallet transactions");
            }
        }

        /// <summary>
        /// Gets transactions filtered by tag
        /// </summary>
        [HttpGet("filter/by-tag/{tagId}")]
        [SwaggerOperation(Summary = "Get transactions by tag.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<TransactionResponse>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetTransactionsByTag(int tagId)
        {
            try
            {
                var userId = GetCurrentUserId();
                var transactions = await _transactionService.GetTransactionsByTagAsync(userId, tagId);
                return Ok(transactions);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting transactions by tag");
                return Problem("An error occurred while retrieving transactions by tag");
            }
        }

        /// <summary>
        /// Gets all user transactions
        /// </summary>
        [HttpGet]
        [SwaggerOperation(Summary = "Get all user transactions.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<TransactionResponse>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetUserTransactions()
        {
            try
            {
                var userId = GetCurrentUserId();
                var transactions = await _transactionService.GetUserTransactionsAsync(userId);
                return Ok(transactions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user transactions");
                return Problem("An error occurred while retrieving user transactions");
            }
        }

        /// <summary>
        /// Deletes a transaction
        /// </summary>
        [HttpDelete("{transactionId}")]
        [SwaggerOperation(Summary = "Delete transaction.")]
        [SwaggerResponse(StatusCodes.Status204NoContent, "Transaction deleted.")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteTransaction(int transactionId)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _transactionService.DeleteTransactionAsync(userId, transactionId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting transaction");
                return Problem("An error occurred while deleting transaction");
            }
        }

        /// <summary>
        /// Transfers funds between wallets
        /// </summary>
        [HttpPost("transfer")]
        [SwaggerOperation(Summary = "Transfer funds between wallets.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(TransferResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> TransferFunds([FromBody] TransferCreate request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var result = await _transactionService.TransferFundsAsync(userId, request);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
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
                _logger.LogError(ex, "Error transferring funds");
                return Problem("An error occurred while transferring funds");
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