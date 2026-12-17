using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Authorization;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;
using VetKlinik.ViewModels.Vaccines;

namespace VetKlinik.Controllers;

[Authorize(Policy = Policies.AuthenticatedUser)]
public class VaccinesController : Controller
{
    private readonly IVaccineService _vaccineService;
    private readonly IPetService _petService;

    public VaccinesController(IVaccineService vaccineService, IPetService petService)
    {
        _vaccineService = vaccineService;
        _petService = petService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? petId = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);
        var isVet = User.IsInRole(Roles.Veteriner);

        string? selectedPetName = null;
        if (petId.HasValue)
        {
            var pet = await _petService.GetByIdAsync(petId.Value);
            if (pet == null)
                return NotFound();

            var canView = await _vaccineService.CanUserAccessPetVaccinesAsync(
                petId.Value, userId, isAdmin, isVet, requireWrite: false);
            if (!canView)
                return Forbid();

            selectedPetName = pet.Name;
        }

        var model = new VaccineOverviewViewModel
        {
            Upcoming = await _vaccineService.GetUpcomingForUserAsync(userId, isAdmin, isVet, petId),
            History = await _vaccineService.GetHistoryForUserAsync(userId, isAdmin, isVet, petId),
            SelectedPetId = petId,
            SelectedPetName = selectedPetName,
            CanWrite = isAdmin || isVet
        };

        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = Policies.VeterinerOrAdmin)]
    public async Task<IActionResult> Create(int? petId = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);
        var isVet = User.IsInRole(Roles.Veteriner);

        if (petId.HasValue)
        {
            var pet = await _petService.GetByIdAsync(petId.Value);
            if (pet == null)
                return NotFound();

            if (!await _vaccineService.CanUserAccessPetVaccinesAsync(petId.Value, userId, isAdmin, isVet, requireWrite: true))
                return Forbid();
        }

        var authorizedPets = await _vaccineService.GetAuthorizedPetsForWriteAsync(userId, isAdmin, isVet);
        if (authorizedPets.Count == 0)
        {
            TempData["ErrorMessage"] = "Aşı kaydı ekleyebileceğiniz yetkili bir evcil hayvan bulunmamaktadır.";
            return RedirectToAction(nameof(Index));
        }

        var model = new VaccineRecordFormViewModel
        {
            PetId = petId ?? authorizedPets[0].Id,
            Pets = BuildPetSelectList(authorizedPets, petId ?? authorizedPets[0].Id)
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Policies.VeterinerOrAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccineRecordFormViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);
        var isVet = User.IsInRole(Roles.Veteriner);

        if (!await _vaccineService.CanUserAccessPetVaccinesAsync(model.PetId, userId, isAdmin, isVet, requireWrite: true))
            return Forbid();

        if (!ModelState.IsValid)
        {
            await PopulatePetsAsync(model, userId, isAdmin, isVet);
            return View(model);
        }

        var result = await _vaccineService.CreateAsync(new VaccineEditDto
        {
            PetId = model.PetId,
            VaccineName = model.VaccineName,
            DateGiven = model.DateGiven,
            NextDoseDate = model.NextDoseDate,
            Notes = model.Notes
        });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı eklenemedi.");
            await PopulatePetsAsync(model, userId, isAdmin, isVet);
            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index), new { petId = model.PetId });
    }

    [HttpGet]
    [Authorize(Policy = Policies.VeterinerOrAdmin)]
    public async Task<IActionResult> Edit(int id)
    {
        var record = await _vaccineService.GetByIdAsync(id);
        if (record == null)
            return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);
        var isVet = User.IsInRole(Roles.Veteriner);

        if (!await _vaccineService.CanUserAccessPetVaccinesAsync(record.PetId, userId, isAdmin, isVet, requireWrite: true))
            return Forbid();

        var model = new VaccineRecordFormViewModel
        {
            Id = record.Id,
            PetId = record.PetId,
            VaccineName = record.VaccineName,
            DateGiven = record.DateGiven,
            NextDoseDate = record.NextDoseDate,
            Notes = record.Notes
        };

        await PopulatePetsAsync(model, userId, isAdmin, isVet);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = Policies.VeterinerOrAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccineRecordFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var existing = await _vaccineService.GetByIdAsync(id);
        if (existing == null)
            return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);
        var isVet = User.IsInRole(Roles.Veteriner);

        if (!await _vaccineService.CanUserAccessPetVaccinesAsync(existing.PetId, userId, isAdmin, isVet, requireWrite: true) ||
            !await _vaccineService.CanUserAccessPetVaccinesAsync(model.PetId, userId, isAdmin, isVet, requireWrite: true))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            await PopulatePetsAsync(model, userId, isAdmin, isVet);
            return View(model);
        }

        var result = await _vaccineService.UpdateAsync(id, new VaccineEditDto
        {
            PetId = model.PetId,
            VaccineName = model.VaccineName,
            DateGiven = model.DateGiven,
            NextDoseDate = model.NextDoseDate,
            Notes = model.Notes
        });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Güncelleme başarısız oldu.");
            await PopulatePetsAsync(model, userId, isAdmin, isVet);
            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index), new { petId = model.PetId });
    }

    [HttpGet]
    [Authorize(Policy = Policies.VeterinerOrAdmin)]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await _vaccineService.GetByIdAsync(id);
        if (record == null)
            return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);
        var isVet = User.IsInRole(Roles.Veteriner);

        if (!await _vaccineService.CanUserAccessPetVaccinesAsync(record.PetId, userId, isAdmin, isVet, requireWrite: true))
            return Forbid();

        return View(record);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Policy = Policies.VeterinerOrAdmin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var record = await _vaccineService.GetByIdAsync(id);
        if (record == null)
            return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);
        var isVet = User.IsInRole(Roles.Veteriner);

        if (!await _vaccineService.CanUserAccessPetVaccinesAsync(record.PetId, userId, isAdmin, isVet, requireWrite: true))
            return Forbid();

        var petId = record.PetId;
        var result = await _vaccineService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index), new { petId });
    }

    private async Task PopulatePetsAsync(
        VaccineRecordFormViewModel model, string? userId, bool isAdmin, bool isVeteriner)
    {
        var pets = await _vaccineService.GetAuthorizedPetsForWriteAsync(userId, isAdmin, isVeteriner);
        model.Pets = BuildPetSelectList(pets, model.PetId);
    }

    private static SelectList BuildPetSelectList(IReadOnlyList<Pet> pets, int selectedId)
    {
        return new SelectList(
            pets.Select(p => new
            {
                p.Id,
                Display = $"{p.Name} ({p.Species} - {p.Owner?.FullName ?? p.OwnerId})"
            }),
            "Id",
            "Display",
            selectedId);
    }
}
