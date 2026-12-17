using VetKlinik.DTOs;

namespace VetKlinik.Services.Interfaces;

public interface IReportService
{
    Task<IReadOnlyList<VeterinarianApiDto>> GetVeterinarianDirectoryAsync(
        string? specialty = null, int? serviceId = null);

    Task<IReadOnlyList<AvailableVeterinarianApiDto>> GetAvailableVeterinariansAsync(
        int serviceId, DateOnly date);

    Task<IReadOnlyList<AppointmentReportItemDto>> GetAppointmentReportAsync(
        DateOnly? from = null, DateOnly? to = null);

    Task<RevenueReportDto> GetRevenueReportAsync(
        DateOnly? from = null, DateOnly? to = null);
}
