using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.DTOs;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/veterinarians")]
[AllowAnonymous]
public class VeterinariansApiController : ControllerBase
{
    private readonly IReportService _reportService;

    public VeterinariansApiController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<VeterinarianApiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll([FromQuery] string? specialty = null, [FromQuery] int? serviceId = null)
    {
        if (serviceId.HasValue && serviceId.Value <= 0)
            return BadRequest(new { error = "serviceId sıfırdan büyük olmalıdır." });

        var result = await _reportService.GetVeterinarianDirectoryAsync(specialty, serviceId);
        return Ok(result);
    }
}
