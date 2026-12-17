using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;

namespace VetKlinik.Services.Interfaces;

public interface IPetService
{
    Task<IReadOnlyList<PetListItemDto>> GetPetsForUserAsync(string? userId, bool isAdmin);
    Task<Pet?> GetByIdAsync(int id, bool includeDetails = false);
    Task<int> GetAppointmentCountAsync(int petId);
    Task<IReadOnlyList<AppUser>> GetAllOwnersAsync();
    Task<ServiceResult<int>> CreateAsync(PetCreateDto dto);
    Task<ServiceResult<string?>> UpdateAsync(int id, PetUpdateDto dto, bool canChangeOwner);
    Task<ServiceResult<string?>> DeleteAsync(int id);
}
