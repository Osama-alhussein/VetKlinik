using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;

namespace VetKlinik.Services.Interfaces;

public interface IClinicService
{
    Task<IReadOnlyList<Clinic>> GetAllAsync();
    Task<Clinic?> GetByIdAsync(int id);
    Task<ServiceResult> UpdateAsync(ClinicUpdateDto dto);
}
