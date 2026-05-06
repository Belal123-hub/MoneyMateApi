using Microsoft.AspNetCore.Mvc;
using BLL.Services;
using Swashbuckle.AspNetCore.Annotations;
using DTO.User;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authorization;
using DTO.Auth;


namespace Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController: ControllerBase
    {
        private readonly ILogger<AuthController> _logger;
        private readonly IAuthService _usersService;

        public AuthController(IAuthService usersService, ILogger<AuthController> logger)
        {
            _usersService = usersService;
            _logger = logger;
        }
        [HttpPost("register")]
        [SwaggerOperation(Summary = "Register new user.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(UserResponse))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status500InternalServerError, "InternalServerError.", typeof(Response))]
        public async Task<IActionResult> Register([FromBody] UserRegisterDto model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var userResponse = await _usersService.Register(model);
                return Ok(userResponse);
            }
            catch (ArgumentException ex)
            {
                return BadRequest("User with same email already exists");
            }
            catch (Exception ex)
            {
                return Problem("Something happened during users registration");
            }
        }

        [HttpPost("login")]
        [SwaggerOperation(Summary = "Log in to the system.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(LoginResponseDto))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status500InternalServerError, "InternalServerError.", typeof(Response))]
        public async Task<IActionResult> Login([FromBody] LoginCredentialsDto model)
        {
            try
            {
                return Ok(await _usersService.Login(model));
            }
            catch (ArgumentException ex)
            {
                return BadRequest("Login or maybe password invalid!");
            }
            catch (Exception ex)
            {
                return Problem();
            }
        }

        [HttpPost("refresh")]
        [SwaggerOperation(Summary = "Refresh token.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Success.", typeof(LoginResponseDto))]
        [SwaggerResponse(StatusCodes.Status400BadRequest)]
        [SwaggerResponse(StatusCodes.Status401Unauthorized)]
        [SwaggerResponse(StatusCodes.Status403Forbidden)]
        [SwaggerResponse(StatusCodes.Status500InternalServerError, "InternalServerError.", typeof(Response))]
        public async Task<IActionResult> Refresh([FromBody] RefreshCredentialsDto model)
        {
            try
            {
                return Ok(await _usersService.Refresh(model.RefreshToken));
            }
            catch (SecurityTokenException ex)
            {
                return Unauthorized("Token is expired!");
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound("User is not found!");
            }
            catch (Exception ex)
            {
                return Problem();
            }
        }

        [Authorize]
        [HttpGet("logout")]
        [SwaggerOperation(Summary = "Logout user by invalidating all refresh tokens.")]
        [SwaggerResponse(StatusCodes.Status200OK, "Successfully logged out.")]
        [SwaggerResponse(StatusCodes.Status401Unauthorized, "Unauthorized.")]
        [SwaggerResponse(StatusCodes.Status500InternalServerError, "InternalServerError.", typeof(Response))]
        public async Task<IActionResult> Logout()
        {
            try
            {
                // Get user ID from JWT token claims
                var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == "Id")?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized("Invalid token");
                }

                await _usersService.Logout(userId);
                return Ok(new { message = "Successfully logged out" });
            }
            catch (Exception ex)
            {
                return Problem();
            }
        }
    }
}
