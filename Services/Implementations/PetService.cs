using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Services.Implementations;

public class PetService : IPetService
{
    private readonly ApplicationDbContext _db;

    public PetService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PetListItemDto>> GetPetsForUserAsync(string? userId, bool isAdmin)
    {
        var query = _db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccineRecords)
            .AsQueryable();

        if (!isAdmin)
        {
            if (string.IsNullOrEmpty(userId))
                return [];

            query = query.Where(p => p.OwnerId == userId);
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new PetListItemDto
            {
                Id = p.Id,
                OwnerId = p.OwnerId,
                OwnerName = p.Owner != null ? p.Owner.FullName : p.OwnerId,
                Name = p.Name,
                Species = p.Species,
                Breed = p.Breed,
                BirthDate = p.BirthDate,
                WeightKg = p.WeightKg,
                PhotoPath = p.PhotoPath,
                VaccineCount = p.VaccineRecords.Count
            })
            .ToListAsync();
    }

    public async Task<Pet?> GetByIdAsync(int id, bool includeDetails = false)
    {
        var query = _db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .AsQueryable();

        if (includeDetails)
            query = query.Include(p => p.VaccineRecords.OrderByDescending(v => v.DateGiven));

        return await query.FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<int> GetAppointmentCountAsync(int petId)
    {
        return await _db.Appointments.CountAsync(a => a.PetId == petId);
    }

    public async Task<IReadOnlyList<AppUser>> GetAllOwnersAsync()
    {
        return await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Email)
            .ToListAsync();
    }

    public async Task<ServiceResult<int>> CreateAsync(PetCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.OwnerId) || !await _db.Users.AnyAsync(u => u.Id == dto.OwnerId))
            return ServiceResult<int>.Fail("Geçerli bir hayvan sahibi bulunamadı.");

        if (dto.BirthDate > DateOnly.FromDateTime(DateTime.Today))
            return ServiceResult<int>.Fail("Doğum tarihi gelecekte olamaz.");

        var pet = new Pet
        {
            OwnerId = dto.OwnerId,
            Name = dto.Name.Trim(),
            Species = dto.Species.Trim(),
            Breed = dto.Breed.Trim(),
            BirthDate = dto.BirthDate,
            WeightKg = dto.WeightKg,
            PhotoPath = dto.PhotoPath
        };

        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();

        return ServiceResult<int>.Ok(pet.Id, $"'{pet.Name}' başarıyla eklendi.");
    }

    public async Task<ServiceResult<string?>> UpdateAsync(int id, PetUpdateDto dto, bool canChangeOwner)
    {
        var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == id);
        if (pet == null)
            return ServiceResult<string?>.Fail("Evcil hayvan kaydı bulunamadı.");

        if (dto.BirthDate > DateOnly.FromDateTime(DateTime.Today))
            return ServiceResult<string?>.Fail("Doğum tarihi gelecekte olamaz.");

        if (canChangeOwner && !string.IsNullOrWhiteSpace(dto.OwnerId) && dto.OwnerId != pet.OwnerId)
        {
            if (!await _db.Users.AnyAsync(u => u.Id == dto.OwnerId))
                return ServiceResult<string?>.Fail("Seçilen hayvan sahibi bulunamadı.");

            pet.OwnerId = dto.OwnerId;
        }

        string? photoToDelete = null;
        if (!string.IsNullOrEmpty(dto.NewPhotoPath))
        {
            photoToDelete = pet.PhotoPath;
            pet.PhotoPath = dto.NewPhotoPath;
        }
        else if (dto.RemovePhoto && !string.IsNullOrEmpty(pet.PhotoPath))
        {
            photoToDelete = pet.PhotoPath;
            pet.PhotoPath = null;
        }

        pet.Name = dto.Name.Trim();
        pet.Species = dto.Species.Trim();
        pet.Breed = dto.Breed.Trim();
        pet.BirthDate = dto.BirthDate;
        pet.WeightKg = dto.WeightKg;

        await _db.SaveChangesAsync();
        return ServiceResult<string?>.Ok(photoToDelete, $"'{pet.Name}' bilgileri güncellendi.");
    }

    public async Task<ServiceResult<string?>> DeleteAsync(int id)
    {
        var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == id);
        if (pet == null)
            return ServiceResult<string?>.Fail("Silinmek istenen evcil hayvan bulunamadı.");

        var hasAppointments = await _db.Appointments.AnyAsync(a => a.PetId == id);
        if (hasAppointments)
        {
            return ServiceResult<string?>.Fail(
                "Bu evcil hayvana ait geçmiş veya aktif randevular bulunduğu için silinemez.");
        }

        var oldPhoto = pet.PhotoPath;
        var petName = pet.Name;

        try
        {
            _db.Pets.Remove(pet);
            await _db.SaveChangesAsync();
            return ServiceResult<string?>.Ok(oldPhoto, $"'{petName}' kaydı silindi.");
        }
        catch (DbUpdateException)
        {
            return ServiceResult<string?>.Fail("Veritabanı ilişkileri nedeniyle bu evcil hayvan kaydı silinemiyor.");
        }
    }
}
