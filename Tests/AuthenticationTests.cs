using Xunit;
using Moq;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using todoRefresher.Configuration;
using todoRefresher.Data;
using todoRefresher.Models.DTOs;
using todoRefresher.Models.Entities;
using todoRefresher.Services;
using System.IdentityModel.Tokens.Jwt;

namespace todoRefresher.Tests;

public class AuthenticationTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly AuthService _authService;
    private readonly Mock<IAuditService> _auditServiceMock;
    private readonly JwtSettings _jwtSettings;

    public AuthenticationTests()
    {
        // Setup in-memory database
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);

        // Setup JWT settings
        _jwtSettings = new JwtSettings
        {
            SecretKey = "TestSecretKeyThatIsAtLeast32CharactersLong!",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            ExpirationInMinutes = 60
        };

        var jwtOptions = Options.Create(_jwtSettings);

        // Setup mocks
        _auditServiceMock = new Mock<IAuditService>();
        var loggerMock = new Mock<ILogger<AuthService>>();

        _authService = new AuthService(_context, jwtOptions, _auditServiceMock.Object, loggerMock.Object);

        // Seed test data
        SeedTestData();
    }

    private void SeedTestData()
    {
        var org = new Organization { Id = 1, Name = "Test Org" };
        _context.Organizations.Add(org);

        var user = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
            FirstName = "Test",
            LastName = "User",
            Role = Role.Admin,
            OrganizationId = 1,
            IsActive = true
        };
        _context.Users.Add(user);
        _context.SaveChanges();
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsSuccess()
    {
        var request = new LoginRequestDto
        {
            UsernameOrEmail = "testuser",
            Password = "Password123!"
        };

        var result = await _authService.LoginAsync(request);

        Assert.True(result.Success);
        Assert.NotNull(result.Token);
        Assert.NotNull(result.User);
        Assert.Equal("testuser", result.User.Username);
    }

    [Fact]
    public async Task Login_WithEmail_ReturnsSuccess()
    {
        var request = new LoginRequestDto
        {
            UsernameOrEmail = "test@example.com",
            Password = "Password123!"
        };

        var result = await _authService.LoginAsync(request);

        Assert.True(result.Success);
        Assert.NotNull(result.Token);
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ReturnsFail()
    {
        var request = new LoginRequestDto
        {
            UsernameOrEmail = "testuser",
            Password = "WrongPassword"
        };

        var result = await _authService.LoginAsync(request);

        Assert.False(result.Success);
        Assert.Null(result.Token);
        Assert.Contains("Invalid", result.Message);
    }

    [Fact]
    public async Task Login_WithNonExistentUser_ReturnsFail()
    {
        var request = new LoginRequestDto
        {
            UsernameOrEmail = "nonexistent",
            Password = "Password123!"
        };

        var result = await _authService.LoginAsync(request);

        Assert.False(result.Success);
        Assert.Null(result.Token);
    }

    [Fact]
    public async Task Register_WithValidData_ReturnsSuccess()
    {
        var request = new RegisterRequestDto
        {
            Username = "newuser",
            Email = "newuser@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            FirstName = "New",
            LastName = "User"
        };

        var result = await _authService.RegisterAsync(request);

        Assert.True(result.Success);
        Assert.NotNull(result.Token);
        Assert.NotNull(result.User);
        Assert.Equal("newuser", result.User.Username);
        Assert.Equal("Viewer", result.User.Role); // Default role
    }

    [Fact]
    public async Task Register_WithExistingUsername_ReturnsFail()
    {
        var request = new RegisterRequestDto
        {
            Username = "testuser", // Already exists
            Email = "another@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            FirstName = "Another",
            LastName = "User"
        };

        var result = await _authService.RegisterAsync(request);

        Assert.False(result.Success);
        Assert.Contains("Username", result.Message);
    }

    [Fact]
    public async Task Register_WithExistingEmail_ReturnsFail()
    {
        var request = new RegisterRequestDto
        {
            Username = "anotheruser",
            Email = "test@example.com", // Already exists
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            FirstName = "Another",
            LastName = "User"
        };

        var result = await _authService.RegisterAsync(request);

        Assert.False(result.Success);
        Assert.Contains("Email", result.Message);
    }

    [Fact]
    public void GenerateJwtToken_ContainsCorrectClaims()
    {
        var user = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            FirstName = "Test",
            LastName = "User",
            Role = Role.Admin,
            OrganizationId = 1
        };

        var token = _authService.GenerateJwtToken(user);
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        // JWT uses full claim type URIs
        Assert.Contains(jwtToken.Claims, c => c.Type.EndsWith("nameidentifier") && c.Value == "1");
        Assert.Contains(jwtToken.Claims, c => c.Type.EndsWith("name") && c.Value == "testuser");
        Assert.Contains(jwtToken.Claims, c => c.Type.EndsWith("emailaddress") && c.Value == "test@example.com");
        Assert.Contains(jwtToken.Claims, c => c.Type.EndsWith("role") && c.Value == "Admin");
        Assert.Contains(jwtToken.Claims, c => c.Type == "OrganizationId" && c.Value == "1");
    }

    [Fact]
    public void GenerateJwtToken_IncludesPermissions()
    {
        var user = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            FirstName = "Test",
            LastName = "User",
            Role = Role.Admin,
            OrganizationId = 1
        };

        var token = _authService.GenerateJwtToken(user);
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        var permissions = jwtToken.Claims.Where(c => c.Type == "Permission").Select(c => c.Value).ToList();

        Assert.Contains("TaskCreate", permissions);
        Assert.Contains("TaskUpdate", permissions);
        Assert.Contains("TaskDelete", permissions);
        Assert.Contains("AuditLogRead", permissions);
    }

    [Fact]
    public async Task ChangePassword_WithValidCurrentPassword_Succeeds()
    {
        var changeRequest = new ChangePasswordDto
        {
            CurrentPassword = "Password123!",
            NewPassword = "NewPassword456!",
            ConfirmNewPassword = "NewPassword456!"
        };

        var result = await _authService.ChangePasswordAsync(1, changeRequest);

        Assert.True(result);

        // Verify new password works
        var loginRequest = new LoginRequestDto
        {
            UsernameOrEmail = "testuser",
            Password = "NewPassword456!"
        };
        var loginResult = await _authService.LoginAsync(loginRequest);
        Assert.True(loginResult.Success);
    }

    [Fact]
    public async Task ChangePassword_WithInvalidCurrentPassword_Fails()
    {
        var changeRequest = new ChangePasswordDto
        {
            CurrentPassword = "WrongPassword",
            NewPassword = "NewPassword456!",
            ConfirmNewPassword = "NewPassword456!"
        };

        var result = await _authService.ChangePasswordAsync(1, changeRequest);

        Assert.False(result);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
