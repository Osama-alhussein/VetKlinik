using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.DTOs;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[AllowAnonymous]
public class AppointmentsApiController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly IVeterinaryServiceCatalog _serviceCatalog;

    public AppointmentsApiController(IReportService reportService, IVeterinaryServiceCatalog serviceCatalog)
    {
        _reportService = reportService;
        _serviceCatalog = serviceCatalog;
    }

    [HttpGet("available-veterinarians")]
    [ProducesResponseType(typeof(IReadOnlyList<AvailableVeterinarianApiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailableVeterinarians(
        [FromQuery] int? serviceId,
        [FromQuery] DateOnly? date)
    {
        if (!serviceId.HasValue || serviceId.Value <= 0)
            return BadRequest(new { error = "Geçerli bir serviceId parametresi zorunludur." });

        if (!date.HasValue)
            return BadRequest(new { error = "Geçerli bir date parametresi (yyyy-MM-dd) zorunludur." });

        if (date.Value < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new { error = "Geçmiş bir tarih için uygunluk sorgulanamaz." });

        var service = await _serviceCatalog.GetByIdAsync(serviceId.Value);
        if (service == null || !service.IsActive)
            return NotFound(new { error = "Hizmet bulunamadı veya aktif değil." });

        var result = await _reportService.GetAvailableVeterinariansAsync(serviceId.Value, date.Value);
        return Ok(result);
    }
}
