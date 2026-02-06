using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using todoRefresher.Models.DTOs;
using todoRefresher.Models.Entities;
using todoRefresher.Services;

namespace todoRefresher.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ITaskService _taskService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        ITaskService taskService,
        ICurrentUserService currentUserService,
        ILogger<DashboardController> logger)
    {
        _taskService = taskService;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!_currentUserService.UserId.HasValue || !_currentUserService.OrganizationId.HasValue)
        {
            return RedirectToAction("Login", "Auth");
        }

        var stats = await _taskService.GetStatsAsync(
            _currentUserService.UserId.Value,
            _currentUserService.Role ?? Role.Viewer,
            _currentUserService.OrganizationId.Value);

        ViewData["Stats"] = stats;
        ViewData["Username"] = _currentUserService.Username;
        ViewData["Role"] = _currentUserService.Role?.ToString();

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Board()
    {
        if (!_currentUserService.UserId.HasValue || !_currentUserService.OrganizationId.HasValue)
        {
            return RedirectToAction("Login", "Auth");
        }

        var assignableUsers = await _taskService.GetAssignableUsersAsync(_currentUserService.OrganizationId.Value);
        ViewData["AssignableUsers"] = assignableUsers;
        ViewData["CurrentUserId"] = _currentUserService.UserId.Value;
        ViewData["CurrentUserRole"] = _currentUserService.Role?.ToString();

        return View();
    }
}
