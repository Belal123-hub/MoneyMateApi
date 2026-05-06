using BLL.Configuration;
using DAL.Configuration;
using DAL.Data;
using DTO.User;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Globalization;
using DTO.Auth;

namespace BLL.Services
{

    public interface IAuthService
    {
        Task<UserResponse> Register(UserRegisterDto model);
        Task<LoginResponseDto> Login(LoginCredentialsDto model);
        Task<LoginResponseDto> Refresh(string refreshToken);
        Task Logout(int userId);
    }
    public class AuthService: IAuthService
    {
        private readonly UserManager<User> _userManager;
        private readonly JwtBearerTokenSettings _jwtTokenSettings;
        private readonly ApplicationDbContext _context;

        public AuthService(UserManager<User> userManager, IOptions<JwtBearerTokenSettings> options, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
            _jwtTokenSettings = options.Value;
        }

        public async Task<UserResponse> Register(UserRegisterDto model)
        {
            var existing = await _userManager.FindByEmailAsync(model.Email);
            if (existing != null)
            {
                throw new ArgumentException("User with same email already exists");
            }

            var now = DateTime.UtcNow;
            DateTime? birthDate = null;
            
            // Parse date_of_birth string to DateTime if provided
            if (!string.IsNullOrWhiteSpace(model.DateOfBirth))
            {
                if (DateTime.TryParse(model.DateOfBirth, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                {
                    birthDate = parsedDate;
                }
            }

            var identityUser = new User()
            {
                FullName = model.FullName ?? string.Empty,
                Email = model.Email,
                BirthDate = birthDate,
                PhoneNumber = model.PhoneNumber,
                UserName = model.Email,
                CreateDateTime = now,
                ModifyDateTime = now,
                DefaultCurrency = model.DefaultCurrency,
                AvatarUrl = model.AvatarUrl,
                IsActive = true
            };

            var result = await _userManager.CreateAsync(identityUser, model.Password);
            if (!result.Succeeded)
            {
                throw new Exception($"Some errors during creating user! Data: {result.Errors}");
            }

            // Return UserResponse
            return new UserResponse
            {
                Id = identityUser.Id,
                Email = identityUser.Email ?? string.Empty,
                FullName = identityUser.FullName,
                PhoneNumber = identityUser.PhoneNumber,
                BirthDate = identityUser.BirthDate,
                AvatarUrl = identityUser.AvatarUrl,
                DefaultCurrency = identityUser.DefaultCurrency,
                CreateDateTime = identityUser.CreateDateTime
            };
        }

        public async Task<LoginResponseDto> Login(LoginCredentialsDto model)
        {
            var user = await ValidateUser(model);
            var result = new LoginResponseDto
            {
                AccessToken = await GenerateAccessToken(user),
                RefreshToken = await GenerateRefreshToken(user)
            };
            return result;
        }
        private async Task<User> ValidateUser(LoginCredentialsDto credentials)
        {
            var identityUser = await _userManager.FindByEmailAsync(credentials.Email);
            if (identityUser != null)
            {
                var result = _userManager.PasswordHasher.VerifyHashedPassword(identityUser, identityUser.PasswordHash,
                    credentials.Password);
                if (result == PasswordVerificationResult.Success)
                {
                    return identityUser;
                }
            }

            throw new ArgumentException("Login data was incorrect");
        }
        private async Task<string> GenerateAccessToken(User user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_jwtTokenSettings.secretKey);

            var isAdmin = await _userManager.IsInRoleAsync(user, ApplicationRoleNames.Administrator);

            var descriptior = new SecurityTokenDescriptor
            {
                Audience = _jwtTokenSettings.Audience,
                Issuer = _jwtTokenSettings.Issuer,
                Expires = DateTime.UtcNow.AddSeconds(_jwtTokenSettings.AccessTokenExpiryTimeInSeconds),
                Subject = new ClaimsIdentity(new List<Claim>
                {
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim("Id", user.Id.ToString()),
                    new Claim(ClaimTypes.Role, isAdmin ? ApplicationRoleNames.Administrator : ApplicationRoleNames.User),
                }),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(descriptior);
            var userToken = tokenHandler.WriteToken(token);
            return userToken;
        }

        public async Task<LoginResponseDto> Refresh(string refreshToken)
        {
            var storedToken = await _context.UserRefreshTokens
                .FirstOrDefaultAsync(x => x.Token == refreshToken && x.ExpiryDateTime > DateTime.UtcNow);

            if (storedToken == null)
                throw new SecurityTokenException("Invalid or expired refresh token");

            var user = await _userManager.FindByIdAsync(storedToken.UserId.ToString());
            if (user == null)
                throw new KeyNotFoundException($"User with id = {storedToken.UserId} does not found!");

            // Invalidate old refresh token
            storedToken.ExpiryDateTime = DateTime.UtcNow.AddMinutes(-5);
            await _context.SaveChangesAsync();

            // Return new access token and new refresh token
            return new LoginResponseDto()
            {
                AccessToken = await GenerateAccessToken(user),
                RefreshToken = await GenerateRefreshToken(user)
            };
        }

        public async Task Logout(int userId)
        {
            // Invalidate all refresh tokens for this user
            var userTokens = await _context.UserRefreshTokens
                .Where(x => x.UserId == userId && x.ExpiryDateTime > DateTime.UtcNow)
                .ToListAsync();

            foreach (var token in userTokens)
            {
                token.ExpiryDateTime = DateTime.UtcNow.AddMinutes(-5);
            }
            
            if (userTokens.Any())
            {
                await _context.SaveChangesAsync();
            }
        }

        private async Task<string> GenerateRefreshToken(User user)
        {
            var refreshToken = Guid.NewGuid();
            var refreshTokenString = Convert.ToBase64String(refreshToken.ToByteArray());

            var userRefreshToken = new UserRefreshToken
            {
                UserId = user.Id,
                Token = refreshTokenString,
                ExpiryDateTime = DateTime.UtcNow.AddDays(_jwtTokenSettings.RefreshTokenExpiryTimeInDays)
            };

            _context.UserRefreshTokens.Add(userRefreshToken);
            await _context.SaveChangesAsync();
            return refreshTokenString;
        }


    }
}
