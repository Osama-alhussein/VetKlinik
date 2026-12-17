using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Authorization;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/pets")]
[Authorize(Policy = Policies.AuthenticatedUser)]
public class PetsApiController : ControllerBase
{
    private readonly IPetService _petService;
    private readonly IVaccineService _vaccineService;

    public PetsApiController(IPetService petService, IVaccineService vaccineService)
    {
        _petService = petService;
        _vaccineService = vaccineService;
    }

    [HttpGet("{id:int}/vaccinations")]
    [ProducesResponseType(typeof(PetVaccinationReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVaccinations(int id)
    {
        if (id <= 0)
            return BadRequest(new { error = "Geçersiz evcil hayvan kimliği." });

        var pet = await _petService.GetByIdAsync(id);
        if (pet == null)
            return NotFound(new { error = "Evcil hayvan bulunamadı." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole(Roles.Admin);
        var isVet = User.IsInRole(Roles.Veteriner);

        var canAccess = await _vaccineService.CanUserAccessPetVaccinesAsync(
            id, userId, isAdmin, isVet, requireWrite: false);
        if (!canAccess)
            return Forbid();

        var history = await _vaccineService.GetHistoryForUserAsync(userId, isAdmin, isVet, id);
        var upcoming = await _vaccineService.GetUpcomingForUserAsync(userId, isAdmin, isVet, id);

        var dto = new PetVaccinationReportDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            History = history.Select(MapToApiItem).ToList(),
            Upcoming = upcoming.Select(MapToApiItem).ToList()
        };

        return Ok(dto);
    }

    private static VaccineItemApiDto MapToApiItem(VaccineRecordDto v) => new()
    {
        Id = v.Id,
        VaccineName = v.VaccineName,
        DateGiven = v.DateGiven,
        NextDoseDate = v.NextDoseDate,
        Notes = v.Notes,
        DaysUntilNextDose = v.DaysUntilNextDose
    };
}
