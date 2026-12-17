using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;

namespace VetKlinik.Services.Interfaces;

public interface IDoctorService
{
    Task<IReadOnlyList<DoctorListItemDto>> GetDoctorsForUserAsync(string? userId, bool isAdmin, bool isVeteriner);
    Task<Doctor?> GetByIdAsync(int id);
    Task<Doctor?> GetByUserIdAsync(string userId);
    Task<IReadOnlyList<Specialty>> GetAllSpecialtiesAsync();
    Task<IReadOnlyList<Service>> GetAllServicesAsync();
    Task<int> GetAppointmentCountAsync(int doctorId);
    Task<ServiceResult<int>> CreateAsync(DoctorCreateDto dto);
    Task<ServiceResult> UpdateAsync(int id, DoctorUpdateDto dto);
    Task<ServiceResult> DeleteAsync(int id);
    Task<ServiceResult> AddAvailabilityAsync(DoctorAvailabilityCreateDto dto);
    Task<ServiceResult> DeleteAvailabilityAsync(int doctorId, int availabilityId);
}
