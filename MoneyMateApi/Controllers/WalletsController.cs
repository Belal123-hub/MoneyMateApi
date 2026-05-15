using BLL.Services;
using DTO.Wallet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/wallets")]
    [ApiController]
    [Authorize]
    public class WalletsController : ControllerBase
    {
        private readonly IWalletService _walletService;
        private readonly ILogger<WalletsController> _logger;

        public WalletsController(IWalletService walletService, ILogger<WalletsController> logger)
        {
            _walletService = walletService;
            _logger = logger;
        }

        /// <summary>
        /// Gets total balance across all user's wallets
        /// </summary>
        [HttpGet("user/total")]
        [SwaggerOperation(Summary = "Get total balance across all user wallets.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(WalletTotalBalanceResponse))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetUserTotalBalance()
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _walletService.GetUserTotalBalanceAsync(userId);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user total balance");
                return Problem("An error occurred while retrieving total balance");
            }
        }

        /// <summary>
        /// Creates a new wallet
        /// </summary>
        [HttpPost]
        [SwaggerOperation(Summary = "Create a new wallet.")]
        [SwaggerResponse(StatusCodes.Status201Created, "Wallet created.", typeof(WalletResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status409Conflict, "Wallet with same name already exists")]
        public async Task<IActionResult> CreateWallet([FromBody] WalletCreate request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var userId = GetCurrentUserId();
                var wallet = await _walletService.CreateWalletAsync(userId, request);
                return CreatedAtAction(nameof(GetWallet), new { walletId = wallet.Id }, wallet);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return Conflict(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating wallet");
                return Problem("An error occurred while creating wallet");
            }
        }

        /// <summary>
        /// Gets all wallets for the current user
        /// </summary>
        [HttpGet]
        [SwaggerOperation(Summary = "Get all user wallets.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<WalletResponse>))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetWallets()
        {
            try
            {
                var userId = GetCurrentUserId();
                var wallets = await _walletService.GetWalletsAsync(userId);
                return Ok(wallets);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting wallets");
                return Problem("An error occurred while retrieving wallets");
            }
        }

        /// <summary>Wallets shared with the current user (excludes wallets you own).</summary>
        [HttpGet("shared")]
        [SwaggerOperation(Summary = "List wallets shared with the current user.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<WalletResponse>))]
        public async Task<IActionResult> GetSharedWallets()
        {
            try
            {
                var userId = GetCurrentUserId();
                return Ok(await _walletService.GetSharedWalletsAsync(userId));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting shared wallets");
                return Problem("An error occurred while retrieving shared wallets");
            }
        }

        /// <summary>Share a wallet with another user by email.</summary>
        [HttpPost("{walletId}/share")]
        [SwaggerOperation(Summary = "Share wallet with another user (owner only).")]
        [SwaggerResponse(StatusCodes.Status204NoContent)]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status403Forbidden)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ShareWallet(int walletId, [FromBody] ShareWalletRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                await _walletService.ShareWalletAsync(userId, walletId, request);
                return NoContent();
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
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
                _logger.LogError(ex, "Error sharing wallet");
                return Problem("An error occurred while sharing the wallet");
            }
        }

        [HttpGet("{walletId}/members")]
        [SwaggerOperation(Summary = "List wallet members.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(List<WalletMemberResponse>))]
        public async Task<IActionResult> GetWalletMembers(int walletId)
        {
            try
            {
                var userId = GetCurrentUserId();
                return Ok(await _walletService.GetWalletMembersAsync(userId, walletId));
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting wallet members");
                return Problem("An error occurred while retrieving members");
            }
        }

        [HttpPut("{walletId}/members/{memberUserId}")]
        [SwaggerOperation(Summary = "Update a member role (owner only).")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(WalletMemberResponse))]
        public async Task<IActionResult> UpdateWalletMember(int walletId, int memberUserId, [FromBody] UpdateWalletMemberRoleRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var userId = GetCurrentUserId();
                var updated = await _walletService.UpdateWalletMemberRoleAsync(userId, walletId, memberUserId, request);
                return Ok(updated);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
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
                _logger.LogError(ex, "Error updating wallet member");
                return Problem("An error occurred while updating the member");
            }
        }

        [HttpDelete("{walletId}/members/{memberUserId}")]
        [SwaggerOperation(Summary = "Remove a wallet member (owner only).")]
        [SwaggerResponse(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> RemoveWalletMember(int walletId, int memberUserId)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _walletService.RemoveWalletMemberAsync(userId, walletId, memberUserId);
                return NoContent();
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing wallet member");
                return Problem("An error occurred while removing the member");
            }
        }

        /// <summary>
        /// Gets a specific wallet by ID
        /// </summary>
        [HttpGet("{walletId}")]
        [SwaggerOperation(Summary = "Get wallet by ID.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(WalletResponse))]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetWallet(int walletId)
        {
            try
            {
                var userId = GetCurrentUserId();
                var wallet = await _walletService.GetWalletAsync(userId, walletId);
                return Ok(wallet);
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
                _logger.LogError(ex, "Error getting wallet");
                return Problem("An error occurred while retrieving wallet");
            }
        }

        /// <summary>
        /// Gets wallet balance
        /// </summary>
        [HttpGet("{walletId}/balance")]
        [SwaggerOperation(Summary = "Get wallet balance.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetWalletBalance(int walletId)
        {
            try
            {
                var userId = GetCurrentUserId();
                var balance = await _walletService.GetWalletBalanceAsync(userId, walletId);
                return Ok(new { balance });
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
                _logger.LogError(ex, "Error getting wallet balance");
                return Problem("An error occurred while retrieving wallet balance");
            }
        }

        /// <summary>
        /// Updates an existing wallet
        /// </summary>
        [HttpPut("{walletId}")]
        [SwaggerOperation(Summary = "Update wallet.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(WalletResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        [SwaggerResponse(StatusCodes.Status409Conflict, "Wallet with same name already exists")]
        public async Task<IActionResult> UpdateWallet(int walletId, [FromBody] WalletUpdate request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var userId = GetCurrentUserId();
                var wallet = await _walletService.UpdateWalletAsync(userId, walletId, request);
                return Ok(wallet);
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
                return Conflict(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating wallet");
                return Problem("An error occurred while updating wallet");
            }
        }

        /// <summary>
        /// Deletes a wallet
        /// </summary>
        [HttpDelete("{walletId}")]
        [SwaggerOperation(Summary = "Delete wallet.")]
        [SwaggerResponse(StatusCodes.Status204NoContent, "Wallet deleted.")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteWallet(int walletId)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _walletService.DeleteWalletAsync(userId, walletId);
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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting wallet");
                return Problem("An error occurred while deleting wallet");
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



