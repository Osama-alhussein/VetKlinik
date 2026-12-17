using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Authorization;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Controllers;

[Authorize(Policy = Policies.AuthenticatedUser)]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        if (User.IsInRole(Roles.Admin))
            return RedirectToAction("Index", "Admin");

        if (User.IsInRole(Roles.Veteriner))
            return RedirectToAction(nameof(Veteriner));

        return RedirectToAction(nameof(Member));
    }

    [HttpGet]
    [Authorize(Policy = Policies.VeterinerOnly)]
    public async Task<IActionResult> Veteriner()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var model = await _dashboardService.GetVeterinerDashboardAsync(userId);
        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = Policies.UyeOnly)]
    public async Task<IActionResult> Member()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var model = await _dashboardService.GetMemberDashboardAsync(userId);
        return View(model);
    }
}
