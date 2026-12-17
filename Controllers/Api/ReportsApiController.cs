using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Authorization;
using VetKlinik.DTOs;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = Policies.AdminOnly)]
public class ReportsApiController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsApiController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("appointments")]
    [ProducesResponseType(typeof(IReadOnlyList<AppointmentReportItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAppointmentReport(
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
            return BadRequest(new { error = "'from' tarihi 'to' tarihinden büyük olamaz." });

        var report = await _reportService.GetAppointmentReportAsync(from, to);
        return Ok(report);
    }

    [HttpGet("revenue")]
    [ProducesResponseType(typeof(RevenueReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetRevenueReport(
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
            return BadRequest(new { error = "'from' tarihi 'to' tarihinden büyük olamaz." });

        var report = await _reportService.GetRevenueReportAsync(from, to);
        return Ok(report);
    }
}
