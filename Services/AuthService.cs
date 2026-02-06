using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using todoRefresher.Configuration;
using todoRefresher.Data;
using todoRefresher.Models.DTOs;
using todoRefresher.Models.Entities;

namespace todoRefresher.Services;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _context;
    private readonly JwtSettings _jwtSettings;
    private readonly IAuditService _auditService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        ApplicationDbContext context,
        IOptions<JwtSettings> jwtSettings,
        IAuditService auditService,
        ILogger<AuthService> logger)
    {
        _context = context;
        _jwtSettings = jwtSettings.Value;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, string? ipAddress = null, string? userAgent = null)
    {
        try
        {
            var user = await _context.Users
                .Include(u => u.Organization)
                .FirstOrDefaultAsync(u =>
                    (u.Username == request.UsernameOrEmail || u.Email == request.UsernameOrEmail) &&
                    u.IsActive);

            if (user == null)
            {
                _logger.LogWarning("Login attempt failed - user not found: {UsernameOrEmail}", request.UsernameOrEmail);
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Invalid username/email or password"
                };
            }

            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                await _auditService.LogAsync(user.Id, AuditActions.LoginFailed, "User", user.Id,
                    "Invalid password attempt", ipAddress, userAgent, false, "Invalid password");

                _logger.LogWarning("Login attempt failed - invalid password for user: {Username}", user.Username);
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Invalid username/email or password"
                };
            }

            // Update last login
            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // Generate tokens
            var token = GenerateJwtToken(user);
            var refreshToken = GenerateRefreshToken();
            var expiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes);

            await _auditService.LogAsync(user.Id, AuditActions.Login, "User", user.Id,
                "User logged in successfully", ipAddress, userAgent);

            _logger.LogInformation("User logged in successfully: {Username}", user.Username);

            return new AuthResponseDto
            {
                Success = true,
                Message = "Login successful",
                Token = token,
                RefreshToken = refreshToken,
                ExpiresAt = expiresAt,
                User = user.ToDto()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login for: {UsernameOrEmail}", request.UsernameOrEmail);
            return new AuthResponseDto
            {
                Success = false,
                Message = "An error occurred during login"
            };
        }
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, string? ipAddress = null, string? userAgent = null)
    {
        try
        {
            // Check if username or email already exists
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Username is already taken"
                };
            }

            if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            {
                return new AuthResponseDto
                {
                    Success = false,
                    Message = "Email is already registered"
                };
            }

            // Get or create default organization
            var organization = request.OrganizationId.HasValue
                ? await _context.Organizations.FindAsync(request.OrganizationId.Value)
                : await _context.Organizations.FirstOrDefaultAsync(o => o.ParentOrganizationId == null);

            if (organization == null)
            {
                // Create default organization if none exists
                organization = new Organization
                {
                    Name = "Default Organization",
                    Description = "Default organization for new users"
                };
                _context.Organizations.Add(organization);
                await _context.SaveChangesAsync();
            }

            // Create new user
            var user = new User
            {
                Username = request.Username,
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                FirstName = request.FirstName,
                LastName = request.LastName,
                Role = Role.Viewer, // Default role for new users
                OrganizationId = organization.Id,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Reload with organization
            user = await _context.Users
                .Include(u => u.Organization)
                .FirstAsync(u => u.Id == user.Id);

            // Generate tokens
            var token = GenerateJwtToken(user);
            var refreshToken = GenerateRefreshToken();
            var expiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes);

            await _auditService.LogAsync(user.Id, AuditActions.UserCreate, "User", user.Id,
                "New user registered", ipAddress, userAgent);

            _logger.LogInformation("New user registered: {Username}", user.Username);

            return new AuthResponseDto
            {
                Success = true,
                Message = "Registration successful",
                Token = token,
                RefreshToken = refreshToken,
                ExpiresAt = expiresAt,
                User = user.ToDto()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during registration for: {Username}", request.Username);
            return new AuthResponseDto
            {
                Success = false,
                Message = "An error occurred during registration"
            };
        }
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken)
    {
        // In a production system, you would store and validate refresh tokens
        // For this implementation, we'll return an error as refresh token handling
        // requires additional infrastructure (token storage, rotation, etc.)
        return new AuthResponseDto
        {
            Success = false,
            Message = "Refresh token validation not implemented in this version"
        };
    }

    public async Task<bool> LogoutAsync(int userId)
    {
        try
        {
            await _auditService.LogAsync(userId, AuditActions.Logout, "User", userId, "User logged out");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during logout for user: {UserId}", userId);
            return false;
        }
    }

    public async Task<User?> ValidateTokenAsync(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_jwtSettings.SecretKey);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = _jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);

            if (validatedToken is not JwtSecurityToken jwtToken ||
                !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            {
                return null;
            }

            var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
            {
                return null;
            }

            return await GetUserByIdAsync(userId);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Token validation failed");
            return null;
        }
    }

    public async Task<User?> GetUserByIdAsync(int userId)
    {
        return await _context.Users
            .Include(u => u.Organization)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive);
    }

    public async Task<bool> ChangePasswordAsync(int userId, ChangePasswordDto request)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return false;
            }

            if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            {
                return false;
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            await _auditService.LogAsync(userId, AuditActions.UserUpdate, "User", userId, "Password changed");

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing password for user: {UserId}", userId);
            return false;
        }
    }

    public string GenerateJwtToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.GivenName, user.FirstName),
            new(ClaimTypes.Surname, user.LastName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("OrganizationId", user.OrganizationId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Add permissions as claims
        foreach (var permission in user.Role.GetPermissions())
        {
            claims.Add(new Claim("Permission", permission.ToString()));
        }

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateRefreshToken()
    {
        var randomNumber = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }
}
