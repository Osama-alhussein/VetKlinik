using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Authorization;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Implementations;
using VetKlinik.Services.Interfaces;
using VetKlinik.ViewModels.Pets;

namespace VetKlinik.Controllers;

[Authorize(Roles = $"{Roles.Uye},{Roles.Admin}")]
public class PetsController : Controller
{
    private readonly IPetService _petService;
    private readonly LocalPhotoStorage _photoStorage;
    private readonly IAuthorizationService _authorizationService;

    public PetsController(
        IPetService petService,
        LocalPhotoStorage photoStorage,
        IAuthorizationService authorizationService)
    {
        _petService = petService;
        _photoStorage = photoStorage;
        _authorizationService = authorizationService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);
        var pets = await _petService.GetPetsForUserAsync(userId, isAdmin);
        return View(pets);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var pet = await _petService.GetByIdAsync(id, includeDetails: true);
        if (pet == null)
            return NotFound();

        // Sunucu tarafında IDOR doğrulaması
        var authResult = await _authorizationService.AuthorizeAsync(User, pet, PetOperations.Read);
        if (!authResult.Succeeded)
            return Forbid();

        return View(pet);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new PetFormViewModel
        {
            OwnerId = User.FindFirstValue(ClaimTypes.NameIdentifier)
        };
        await PopulateOwnersIfAdminAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateOwnersIfAdminAsync(model);
            return View(model);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var ownerId = User.IsInRole(Roles.Admin) && !string.IsNullOrWhiteSpace(model.OwnerId)
            ? model.OwnerId
            : currentUserId;

        string? uploadedPhotoPath = null;
        if (model.Photo != null)
            uploadedPhotoPath = await _photoStorage.SavePetPhotoAsync(model.Photo);

        var result = await _petService.CreateAsync(new PetCreateDto
        {
            OwnerId = ownerId,
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            PhotoPath = uploadedPhotoPath
        });

        if (!result.Succeeded)
        {
            _photoStorage.DeleteIfExists(uploadedPhotoPath);
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Evcil hayvan eklenemedi.");
            await PopulateOwnersIfAdminAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Details), new { id = result.Data });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _petService.GetByIdAsync(id);
        if (pet == null)
            return NotFound();

        var authResult = await _authorizationService.AuthorizeAsync(User, pet, PetOperations.Modify);
        if (!authResult.Succeeded)
            return Forbid();

        var model = new PetFormViewModel
        {
            Id = pet.Id,
            OwnerId = pet.OwnerId,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            ExistingPhotoPath = pet.PhotoPath
        };

        await PopulateOwnersIfAdminAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var pet = await _petService.GetByIdAsync(id);
        if (pet == null)
            return NotFound();

        var authResult = await _authorizationService.AuthorizeAsync(User, pet, PetOperations.Modify);
        if (!authResult.Succeeded)
            return Forbid();

        model.ExistingPhotoPath = pet.PhotoPath;

        if (!ModelState.IsValid)
        {
            await PopulateOwnersIfAdminAsync(model);
            return View(model);
        }

        string? newPhotoPath = null;
        if (model.Photo != null)
            newPhotoPath = await _photoStorage.SavePetPhotoAsync(model.Photo);

        var isAdmin = User.IsInRole(Roles.Admin);
        var result = await _petService.UpdateAsync(
            id,
            new PetUpdateDto
            {
                OwnerId = model.OwnerId,
                Name = model.Name,
                Species = model.Species,
                Breed = model.Breed,
                BirthDate = model.BirthDate,
                WeightKg = model.WeightKg,
                NewPhotoPath = newPhotoPath,
                RemovePhoto = model.RemovePhoto
            },
            canChangeOwner: isAdmin);

        if (!result.Succeeded)
        {
            _photoStorage.DeleteIfExists(newPhotoPath);
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Güncelleme başarısız oldu.");
            await PopulateOwnersIfAdminAsync(model);
            return View(model);
        }

        // Eski fotoğraf yalnızca güncelleme veritabanına yazıldıktan sonra silinir
        _photoStorage.DeleteIfExists(result.Data);

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _petService.GetByIdAsync(id, includeDetails: true);
        if (pet == null)
            return NotFound();

        var authResult = await _authorizationService.AuthorizeAsync(User, pet, PetOperations.Modify);
        if (!authResult.Succeeded)
            return Forbid();

        var model = new PetDeleteViewModel
        {
            Pet = pet,
            AppointmentCount = await _petService.GetAppointmentCountAsync(id),
            VaccineCount = pet.VaccineRecords.Count
        };

        return View(model);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await _petService.GetByIdAsync(id);
        if (pet == null)
            return NotFound();

        var authResult = await _authorizationService.AuthorizeAsync(User, pet, PetOperations.Modify);
        if (!authResult.Succeeded)
            return Forbid();

        var result = await _petService.DeleteAsync(id);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Delete), new { id });
        }

        _photoStorage.DeleteIfExists(result.Data);

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateOwnersIfAdminAsync(PetFormViewModel model)
    {
        if (!User.IsInRole(Roles.Admin))
            return;

        var owners = await _petService.GetAllOwnersAsync();
        model.Owners = new SelectList(
            owners.Select(u => new { u.Id, Display = $"{u.FullName} ({u.Email})" }),
            "Id",
            "Display",
            model.OwnerId);
    }
}
