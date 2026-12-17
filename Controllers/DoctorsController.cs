using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Authorization;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;
using VetKlinik.ViewModels.Doctors;

namespace VetKlinik.Controllers;

[Authorize(Policy = Policies.AuthenticatedUser)]
public class DoctorsController : Controller
{
    private readonly IDoctorService _doctorService;
    private readonly IClinicService _clinicService;

    public DoctorsController(IDoctorService doctorService, IClinicService clinicService)
    {
        _doctorService = doctorService;
        _clinicService = clinicService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);
        var isVet = User.IsInRole(Roles.Veteriner);

        var doctors = await _doctorService.GetDoctorsForUserAsync(userId, isAdmin, isVet);
        ViewData["ScopeDescription"] = isAdmin
            ? "Tüm veteriner hekimler (yönetici görünümü)"
            : isVet
                ? "Kendi veteriner hekim profiliniz"
                : "Müsaitlik takvimi bulunan veteriner hekimler";

        return View(doctors);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var doctor = await _doctorService.GetByIdAsync(id);
        if (doctor == null)
            return NotFound();

        if (!User.IsInRole(Roles.Admin))
        {
            if (User.IsInRole(Roles.Veteriner))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (doctor.UserId != userId)
                    return Forbid();
            }
            else if (doctor.Availabilities.Count == 0)
            {
                // Üyeler yalnızca müsaitliği olan hekimlerin profilini görebilir
                return Forbid();
            }
        }

        return View(doctor);
    }

    [HttpGet]
    [Authorize(Policy = Policies.VeterinerOnly)]
    public async Task<IActionResult> MyProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var doctor = await _doctorService.GetByUserIdAsync(userId);
        if (doctor == null)
        {
            TempData["ErrorMessage"] = "Hesabınıza bağlı bir veteriner hekim profili bulunamadı.";
            return RedirectToAction("Index", "Home");
        }

        return View("Details", doctor);
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Create()
    {
        var clinics = await _clinicService.GetAllAsync();
        if (clinics.Count == 0)
        {
            TempData["ErrorMessage"] = "Veteriner eklemeden önce en az bir klinik tanımlı olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        var model = new DoctorFormViewModel
        {
            ClinicId = clinics[0].Id
        };
        await PopulateSelectionsAsync(model, clinics);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DoctorFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateSelectionsAsync(model);
            return View(model);
        }

        var result = await _doctorService.CreateAsync(new DoctorCreateDto
        {
            ClinicId = model.ClinicId,
            FullName = model.FullName,
            Email = model.Email,
            PhoneNumber = model.PhoneNumber,
            Password = model.Password!,
            SpecialtyIds = model.SelectedSpecialtyIds,
            NewSpecialties = model.NewSpecialties,
            ServiceIds = model.SelectedServiceIds
        });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Veteriner eklenemedi.");
            await PopulateSelectionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Details), new { id = result.Data });
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Edit(int id)
    {
        var doctor = await _doctorService.GetByIdAsync(id);
        if (doctor == null)
            return NotFound();

        var model = new DoctorFormViewModel
        {
            Id = doctor.Id,
            ClinicId = doctor.ClinicId,
            FullName = doctor.FullName,
            Email = doctor.User?.Email ?? string.Empty,
            PhoneNumber = doctor.User?.PhoneNumber,
            SelectedSpecialtyIds = doctor.Specialties.Select(s => s.Id).ToList(),
            SelectedServiceIds = doctor.Services.Select(s => s.Id).ToList()
        };

        await PopulateSelectionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DoctorFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            await PopulateSelectionsAsync(model);
            return View(model);
        }

        var result = await _doctorService.UpdateAsync(id, new DoctorUpdateDto
        {
            ClinicId = model.ClinicId,
            FullName = model.FullName,
            Email = model.Email,
            PhoneNumber = model.PhoneNumber,
            SpecialtyIds = model.SelectedSpecialtyIds,
            NewSpecialties = model.NewSpecialties,
            ServiceIds = model.SelectedServiceIds
        });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Güncelleme başarısız oldu.");
            await PopulateSelectionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Delete(int id)
    {
        var doctor = await _doctorService.GetByIdAsync(id);
        if (doctor == null)
            return NotFound();

        var model = new DoctorDeleteViewModel
        {
            Doctor = doctor,
            AppointmentCount = await _doctorService.GetAppointmentCountAsync(id)
        };

        return View(model);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _doctorService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Availabilities(int id)
    {
        var doctor = await _doctorService.GetByIdAsync(id);
        if (doctor == null)
            return NotFound();

        var model = new DoctorAvailabilityFormViewModel
        {
            DoctorId = doctor.Id,
            DoctorName = doctor.FullName,
            ClinicOpenTime = doctor.Clinic?.OpenTime ?? new TimeOnly(9, 0),
            ClinicCloseTime = doctor.Clinic?.CloseTime ?? new TimeOnly(18, 0),
            ExistingSlots = doctor.Availabilities.ToList()
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(DoctorAvailabilityFormViewModel model)
    {
        var doctor = await _doctorService.GetByIdAsync(model.DoctorId);
        if (doctor == null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            HydrateAvailabilityModel(model, doctor);
            return View(nameof(Availabilities), model);
        }

        var result = await _doctorService.AddAvailabilityAsync(new DoctorAvailabilityCreateDto
        {
            DoctorId = model.DoctorId,
            Day = model.Day,
            StartTime = model.StartTime,
            EndTime = model.EndTime
        });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Müsaitlik eklenemedi.");
            HydrateAvailabilityModel(model, doctor);
            return View(nameof(Availabilities), model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Availabilities), new { id = model.DoctorId });
    }

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int doctorId, int availabilityId)
    {
        var result = await _doctorService.DeleteAvailabilityAsync(doctorId, availabilityId);
        if (!result.Succeeded)
            TempData["ErrorMessage"] = result.ErrorMessage;
        else
            TempData["SuccessMessage"] = result.SuccessMessage;

        return RedirectToAction(nameof(Availabilities), new { id = doctorId });
    }

    private static void HydrateAvailabilityModel(DoctorAvailabilityFormViewModel model, Doctor doctor)
    {
        model.DoctorName = doctor.FullName;
        model.ClinicOpenTime = doctor.Clinic?.OpenTime ?? new TimeOnly(9, 0);
        model.ClinicCloseTime = doctor.Clinic?.CloseTime ?? new TimeOnly(18, 0);
        model.ExistingSlots = doctor.Availabilities.ToList();
    }

    private async Task PopulateSelectionsAsync(DoctorFormViewModel model, IReadOnlyList<Clinic>? clinics = null)
    {
        clinics ??= await _clinicService.GetAllAsync();
        model.Clinics = new SelectList(clinics, nameof(Clinic.Id), nameof(Clinic.Name), model.ClinicId);
        model.AvailableSpecialties = await _doctorService.GetAllSpecialtiesAsync();
        model.AvailableServices = await _doctorService.GetAllServicesAsync();
    }
}
