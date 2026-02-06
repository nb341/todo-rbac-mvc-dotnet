using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using todoRefresher.Models.DTOs;
using todoRefresher.Services;

namespace todoRefresher.Controllers;

public class AuthController : Controller
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<AuthController> _logger;
    private const string JwtCookieName = "jwt_token";

    public AuthController(
        IAuthService authService,
        ICurrentUserService currentUserService,
        ILogger<AuthController> logger)
    {
        _authService = authService;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (_currentUserService.IsAuthenticated)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginRequestDto model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        var result = await _authService.LoginAsync(model, ipAddress, userAgent);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "Login failed");
            return View(model);
        }

        // Store JWT in HTTP-only cookie
        SetJwtCookie(result.Token!, result.ExpiresAt!.Value, model.RememberMe);

        _logger.LogInformation("User {Username} logged in", result.User?.Username);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (_currentUserService.IsAuthenticated)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterRequestDto model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        var result = await _authService.RegisterAsync(model, ipAddress, userAgent);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "Registration failed");
            return View(model);
        }

        // Store JWT in HTTP-only cookie
        SetJwtCookie(result.Token!, result.ExpiresAt!.Value, false);

        _logger.LogInformation("New user registered: {Username}", result.User?.Username);

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        if (_currentUserService.UserId.HasValue)
        {
            await _authService.LogoutAsync(_currentUserService.UserId.Value);
        }

        // Remove JWT cookie
        Response.Cookies.Delete(JwtCookieName);

        return RedirectToAction("Login");
    }

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword()
    {
        return View();
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!_currentUserService.UserId.HasValue)
        {
            return RedirectToAction("Login");
        }

        var result = await _authService.ChangePasswordAsync(_currentUserService.UserId.Value, model);

        if (!result)
        {
            ModelState.AddModelError(string.Empty, "Current password is incorrect");
            return View(model);
        }

        TempData["SuccessMessage"] = "Password changed successfully";
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private void SetJwtCookie(string token, DateTime expiresAt, bool rememberMe)
    {
        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = rememberMe ? expiresAt : null // Session cookie if not remember me
        };

        Response.Cookies.Append(JwtCookieName, token, cookieOptions);
    }
}
