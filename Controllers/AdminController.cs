using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Authorization;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;
using VetKlinik.ViewModels.Admin;

namespace VetKlinik.Controllers;

[Authorize(Policy = Policies.AdminOnly)]
public class AdminController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IDashboardService _dashboardService;

    public AdminController(UserManager<AppUser> userManager, IDashboardService dashboardService)
    {
        _userManager = userManager;
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await _dashboardService.GetAdminDashboardAsync();
        return View(model);
    }

    [HttpGet]
    public IActionResult Reports()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Users()
    {
        var users = await _userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        var model = new List<UserRoleListItemViewModel>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            model.Add(new UserRoleListItemViewModel
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Roles = roles
            });
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> EditRoles(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return BadRequest();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
            return NotFound();

        var currentRoles = await _userManager.GetRolesAsync(user);

        var model = new EditUserRolesViewModel
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            AvailableRoles = Roles.All,
            SelectedRoles = currentRoles.ToList()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRoles(EditUserRolesViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user == null)
            return NotFound();

        model.AvailableRoles = Roles.All;
        model.FullName = user.FullName;
        model.Email = user.Email ?? string.Empty;

        var selected = (model.SelectedRoles ?? [])
            .Where(r => Roles.All.Contains(r))
            .Distinct()
            .ToList();

        if (selected.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Kullanıcıya en az bir rol atanmalıdır.");
            return View(model);
        }

        // Yöneticinin kendi Admin yetkisini yanlışlıkla kaldırmasını engelle
        var currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (user.Id == currentAdminId && !selected.Contains(Roles.Admin))
        {
            ModelState.AddModelError(string.Empty, "Kendi Admin rolünüzü kaldıramazsınız.");
            return View(model);
        }

        var existingRoles = await _userManager.GetRolesAsync(user);
        var toAdd = selected.Except(existingRoles).ToList();
        var toRemove = existingRoles.Except(selected).ToList();

        if (toRemove.Contains(Roles.Admin))
        {
            var admins = await _userManager.GetUsersInRoleAsync(Roles.Admin);
            if (admins.Count <= 1)
            {
                ModelState.AddModelError(string.Empty, "Sistemdeki son Admin kullanıcısının yetkisi kaldırılamaz.");
                return View(model);
            }
        }

        if (toAdd.Count > 0)
        {
            var addResult = await _userManager.AddToRolesAsync(user, toAdd);
            if (!addResult.Succeeded)
            {
                foreach (var error in addResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }
        }

        if (toRemove.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, toRemove);
            if (!removeResult.Succeeded)
            {
                foreach (var error in removeResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }
        }

        TempData["SuccessMessage"] = $"{user.Email} kullanıcısının rolleri güncellendi.";
        return RedirectToAction(nameof(Users));
    }
}
