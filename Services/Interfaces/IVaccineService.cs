using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;

namespace VetKlinik.Services.Interfaces;

public interface IVaccineService
{
    Task<IReadOnlyList<VaccineRecordDto>> GetHistoryForUserAsync(
        string? userId, bool isAdmin, bool isVeteriner, int? petId = null);

    Task<IReadOnlyList<VaccineRecordDto>> GetUpcomingForUserAsync(
        string? userId, bool isAdmin, bool isVeteriner, int? petId = null, int? withinDays = null);

    Task<VaccineRecord?> GetByIdAsync(int id);

    Task<bool> CanUserAccessPetVaccinesAsync(
        int petId, string? userId, bool isAdmin, bool isVeteriner, bool requireWrite);

    Task<IReadOnlyList<Pet>> GetAuthorizedPetsForWriteAsync(
        string? userId, bool isAdmin, bool isVeteriner);

    Task<ServiceResult<int>> CreateAsync(VaccineEditDto dto);
    Task<ServiceResult> UpdateAsync(int id, VaccineEditDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
