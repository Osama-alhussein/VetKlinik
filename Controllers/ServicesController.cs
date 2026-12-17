using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Authorization;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;
using VetKlinik.ViewModels.Services;

namespace VetKlinik.Controllers;

[Authorize(Policy = Policies.AuthenticatedUser)]
public class ServicesController : Controller
{
    private readonly IVeterinaryServiceCatalog _serviceCatalog;
    private readonly IClinicService _clinicService;

    public ServicesController(IVeterinaryServiceCatalog serviceCatalog, IClinicService clinicService)
    {
        _serviceCatalog = serviceCatalog;
        _clinicService = clinicService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);
        var isVet = User.IsInRole(Roles.Veteriner);

        var services = await _serviceCatalog.GetServicesForUserAsync(userId, isAdmin, isVet);
        ViewData["ScopeDescription"] = isAdmin
            ? "Tüm klinik hizmetleri (yönetici görünümü)"
            : isVet
                ? "Çalışma alanınıza tanımlı veteriner hizmetleri"
                : "Randevu alınabilir aktif veteriner hizmetleri";

        return View(services);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var service = await _serviceCatalog.GetByIdAsync(id);
        if (service == null)
            return NotFound();

        if (!User.IsInRole(Roles.Admin))
        {
            if (User.IsInRole(Roles.Veteriner))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
                var canAccess = await _serviceCatalog.CanVeterinerAccessServiceAsync(id, userId);
                if (!canAccess)
                    return Forbid();
            }
            else if (!service.IsActive)
            {
                // Üyeler pasif hizmetlere doğrudan ID ile erişemez
                return Forbid();
            }
        }

        return View(service);
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Create()
    {
        var clinics = await _clinicService.GetAllAsync();
        if (clinics.Count == 0)
        {
            TempData["ErrorMessage"] = "Hizmet eklemeden önce en az bir klinik tanımlı olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        var model = new ServiceFormViewModel
        {
            ClinicId = clinics[0].Id,
            Clinics = new SelectList(clinics, nameof(Clinic.Id), nameof(Clinic.Name), clinics[0].Id)
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateClinicsAsync(model);
            return View(model);
        }

        var result = await _serviceCatalog.CreateAsync(new ServiceEditDto
        {
            ClinicId = model.ClinicId,
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            IsActive = model.IsActive
        });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet eklenemedi.");
            await PopulateClinicsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _serviceCatalog.GetByIdAsync(id);
        if (service == null)
            return NotFound();

        var model = new ServiceFormViewModel
        {
            Id = service.Id,
            ClinicId = service.ClinicId,
            Name = service.Name,
            Description = service.Description,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            IsActive = service.IsActive
        };

        await PopulateClinicsAsync(model);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            await PopulateClinicsAsync(model);
            return View(model);
        }

        var result = await _serviceCatalog.UpdateAsync(id, new ServiceEditDto
        {
            ClinicId = model.ClinicId,
            Name = model.Name,
            Description = model.Description,
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            IsActive = model.IsActive
        });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet güncellenemedi.");
            await PopulateClinicsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _serviceCatalog.GetByIdAsync(id);
        if (service == null)
            return NotFound();

        var (appointmentCount, doctorCount) = await _serviceCatalog.GetDependencyCountsAsync(id);
        var model = new ServiceDeleteViewModel
        {
            Service = service,
            AppointmentCount = appointmentCount,
            DoctorCount = doctorCount
        };

        return View(model);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _serviceCatalog.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateClinicsAsync(ServiceFormViewModel model)
    {
        var clinics = await _clinicService.GetAllAsync();
        model.Clinics = new SelectList(clinics, nameof(Clinic.Id), nameof(Clinic.Name), model.ClinicId);
    }
}
