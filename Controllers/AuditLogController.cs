using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using todoRefresher.Authorization;
using todoRefresher.Models.DTOs;
using todoRefresher.Models.Entities;
using todoRefresher.Services;

namespace todoRefresher.Controllers;

[Authorize]
[RequireRole(Role.Admin)]
public class AuditLogController : Controller
{
    private readonly IAuditService _auditService;
    private readonly ICurrentUserService _currentUserService;

    public AuditLogController(IAuditService auditService, ICurrentUserService currentUserService)
    {
        _auditService = auditService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}
