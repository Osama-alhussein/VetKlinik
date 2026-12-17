using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Authorization;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;
using VetKlinik.ViewModels.Appointments;

namespace VetKlinik.Controllers;

[Authorize(Policy = Policies.AuthenticatedUser)]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IVeterinaryServiceCatalog _serviceCatalog;
    private readonly IAuthorizationService _authorizationService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IVeterinaryServiceCatalog serviceCatalog,
        IAuthorizationService authorizationService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _serviceCatalog = serviceCatalog;
        _authorizationService = authorizationService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var appointments = await _appointmentService.GetAppointmentsForUserAsync(
            userId,
            User.IsInRole(Roles.Admin),
            User.IsInRole(Roles.Veteriner),
            User.IsInRole(Roles.Uye));

        return View(appointments);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment == null)
            return NotFound();

        // Sunucu tarafında IDOR doğrulaması
        var authResult = await _authorizationService.AuthorizeAsync(User, appointment, AppointmentOperations.Read);
        if (!authResult.Succeeded)
            return Forbid();

        return View(appointment);
    }

    [HttpGet]
    [Authorize(Roles = $"{Roles.Uye},{Roles.Admin}")]
    public async Task<IActionResult> Create()
    {
        var model = new AppointmentCreateViewModel();
        await PopulateCreateSelectionsAsync(model);

        if (model.Pets == null || !model.Pets.Any())
        {
            TempData["ErrorMessage"] = "Randevu almadan önce en az bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        if (model.Services == null || !model.Services.Any())
        {
            TempData["ErrorMessage"] = "Şu anda randevuya açık aktif bir hizmet bulunmamaktadır.";
            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.Uye},{Roles.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCreateSelectionsAsync(model);
            return View(model);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);

        var result = await _appointmentService.CreateAsync(
            new AppointmentCreateDto
            {
                PetId = model.PetId,
                ServiceId = model.ServiceId,
                DoctorId = model.DoctorId,
                Date = model.Date,
                StartTime = model.StartTime
            },
            userId,
            isAdmin);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu oluşturulamadı.");
            await PopulateCreateSelectionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Details), new { id = result.Data });
    }

    [HttpGet]
    [Authorize(Roles = $"{Roles.Uye},{Roles.Admin}")]
    public async Task<IActionResult> GetDoctorsForService(int serviceId)
    {
        var doctors = await _appointmentService.GetAvailableDoctorsForServiceAsync(serviceId);
        return Json(doctors);
    }

    [HttpGet]
    [Authorize(Roles = $"{Roles.Uye},{Roles.Admin}")]
    public async Task<IActionResult> GetAvailableSlots(int serviceId, int doctorId, DateOnly date)
    {
        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, doctorId, date);
        return Json(slots.Select(s => new
        {
            startTime = s.StartTime.ToString("HH:mm"),
            endTime = s.EndTime.ToString("HH:mm"),
            display = s.Display
        }));
    }

    [HttpGet]
    [Authorize(Policy = Policies.VeterinerOrAdmin)]
    public async Task<IActionResult> Manage(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment == null)
            return NotFound();

        var authResult = await _authorizationService.AuthorizeAsync(User, appointment, AppointmentOperations.Manage);
        if (!authResult.Succeeded)
            return Forbid();

        return View(appointment);
    }

    [HttpPost]
    [Authorize(Policy = Policies.VeterinerOrAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manage(
        int id,
        AppointmentStatus status,
        string? examinationNotes = null,
        string? diagnosis = null,
        string? prescription = null)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment == null)
            return NotFound();

        var authResult = await _authorizationService.AuthorizeAsync(User, appointment, AppointmentOperations.Manage);
        if (!authResult.Succeeded)
            return Forbid();

        var result = await _appointmentService.UpdateStatusAsync(
            id, status, examinationNotes, diagnosis, prescription);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Durum güncellenemedi.");
            return View(appointment);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment == null)
            return NotFound();

        var authResult = await _authorizationService.AuthorizeAsync(User, appointment, AppointmentOperations.Cancel);
        if (!authResult.Succeeded)
            return Forbid();

        var result = await _appointmentService.CancelAsync(id);
        if (!result.Succeeded)
            TempData["ErrorMessage"] = result.ErrorMessage;
        else
            TempData["SuccessMessage"] = result.SuccessMessage;

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Roles = $"{Roles.Uye},{Roles.Admin}")]
    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment == null)
            return NotFound();

        // Sunucu tarafında IDOR doğrulaması: yalnızca randevunun hayvan sahibi veya Admin
        var authResult = await _authorizationService.AuthorizeAsync(User, appointment, AppointmentOperations.Edit);
        if (!authResult.Succeeded)
            return Forbid();

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
        {
            TempData["ErrorMessage"] = "Yalnızca 'Bekliyor' veya 'Onaylandı' durumundaki randevular düzenlenebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new AppointmentEditViewModel
        {
            Id = appointment.Id,
            PetName = appointment.Pet?.Name,
            ServiceId = appointment.ServiceId,
            DoctorId = appointment.DoctorId,
            Date = DateOnly.FromDateTime(appointment.StartTime),
            StartTime = TimeOnly.FromDateTime(appointment.StartTime)
        };
        await PopulateEditSelectionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.Uye},{Roles.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentEditViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment == null)
            return NotFound();

        var authResult = await _authorizationService.AuthorizeAsync(User, appointment, AppointmentOperations.Edit);
        if (!authResult.Succeeded)
            return Forbid();

        model.PetName = appointment.Pet?.Name;

        if (!ModelState.IsValid)
        {
            await PopulateEditSelectionsAsync(model);
            return View(model);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);

        var result = await _appointmentService.RescheduleAsync(
            id,
            new AppointmentRescheduleDto
            {
                ServiceId = model.ServiceId,
                DoctorId = model.DoctorId,
                Date = model.Date,
                StartTime = model.StartTime
            },
            userId,
            isAdmin);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu güncellenemedi.");
            await PopulateEditSelectionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = Policies.AdminOnly)]
    public async Task<IActionResult> Delete(int id)
    {
        var appointment = await _appointmentService.GetByIdAsync(id);
        if (appointment == null)
            return NotFound();

        return View(appointment);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _appointmentService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateEditSelectionsAsync(AppointmentEditViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var activeServices = await _serviceCatalog.GetServicesForUserAsync(userId, isAdmin: false, isVeteriner: false);
        model.Services = new SelectList(
            activeServices.Select(s => new
            {
                s.Id,
                Display = $"{s.Name} ({s.DurationMinutes} dk - {s.Price:N2} ₺)"
            }),
            "Id",
            "Display",
            model.ServiceId);

        var doctors = model.ServiceId > 0
            ? await _appointmentService.GetAvailableDoctorsForServiceAsync(model.ServiceId)
            : [];

        model.Doctors = new SelectList(
            doctors.Select(d => new { d.Id, Display = $"{d.FullName} ({d.ClinicName})" }),
            "Id",
            "Display",
            model.DoctorId);
    }

    private async Task PopulateCreateSelectionsAsync(AppointmentCreateViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);

        var pets = await _petService.GetPetsForUserAsync(userId, isAdmin);
        model.Pets = new SelectList(
            pets.Select(p => new
            {
                p.Id,
                Display = isAdmin ? $"{p.Name} ({p.Species} - {p.OwnerName})" : $"{p.Name} ({p.Species})"
            }),
            "Id",
            "Display",
            model.PetId);

        // Üyeler ve Admin randevu oluştururken yalnızca aktif hizmetleri seçebilir
        var activeServices = await _serviceCatalog.GetServicesForUserAsync(userId, isAdmin: false, isVeteriner: false);
        model.Services = new SelectList(
            activeServices.Select(s => new
            {
                s.Id,
                Display = $"{s.Name} ({s.DurationMinutes} dk - {s.Price:N2} ₺)"
            }),
            "Id",
            "Display",
            model.ServiceId);

        var selectedServiceId = model.ServiceId > 0
            ? model.ServiceId
            : (activeServices.Count > 0 ? activeServices[0].Id : 0);

        if (model.ServiceId == 0 && selectedServiceId > 0)
            model.ServiceId = selectedServiceId;

        var doctors = selectedServiceId > 0
            ? await _appointmentService.GetAvailableDoctorsForServiceAsync(selectedServiceId)
            : [];

        model.Doctors = new SelectList(
            doctors.Select(d => new { d.Id, Display = $"{d.FullName} ({d.ClinicName})" }),
            "Id",
            "Display",
            model.DoctorId);
    }
}
