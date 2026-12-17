using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;

namespace VetKlinik.Services.Interfaces;

public interface IVeterinaryServiceCatalog
{
    Task<IReadOnlyList<ServiceListItemDto>> GetServicesForUserAsync(string? userId, bool isAdmin, bool isVeteriner);
    Task<Service?> GetByIdAsync(int id);
    Task<bool> CanVeterinerAccessServiceAsync(int serviceId, string userId);
    Task<(int AppointmentCount, int DoctorCount)> GetDependencyCountsAsync(int serviceId);
    Task<ServiceResult<int>> CreateAsync(ServiceEditDto dto);
    Task<ServiceResult> UpdateAsync(int id, ServiceEditDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
