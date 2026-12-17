using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Services.Implementations;

public class VaccineService : IVaccineService
{
    private readonly ApplicationDbContext _db;

    public VaccineService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<VaccineRecordDto>> GetHistoryForUserAsync(
        string? userId, bool isAdmin, bool isVeteriner, int? petId = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var query = BuildScopedQuery(userId, isAdmin, isVeteriner, petId);

        var items = await query
            .OrderByDescending(v => v.DateGiven)
            .ThenByDescending(v => v.Id)
            .Select(v => new
            {
                v.Id,
                v.PetId,
                PetName = v.Pet != null ? v.Pet.Name : string.Empty,
                PetSpecies = v.Pet != null ? v.Pet.Species : string.Empty,
                OwnerName = v.Pet != null && v.Pet.Owner != null ? v.Pet.Owner.FullName : string.Empty,
                v.VaccineName,
                v.DateGiven,
                v.NextDoseDate,
                v.Notes
            })
            .ToListAsync();

        return items.Select(v => new VaccineRecordDto
        {
            Id = v.Id,
            PetId = v.PetId,
            PetName = v.PetName,
            PetSpecies = v.PetSpecies,
            OwnerName = v.OwnerName,
            VaccineName = v.VaccineName,
            DateGiven = v.DateGiven,
            NextDoseDate = v.NextDoseDate,
            Notes = v.Notes,
            IsUpcoming = v.NextDoseDate.HasValue && v.NextDoseDate.Value >= today,
            DaysUntilNextDose = v.NextDoseDate.HasValue
                ? v.NextDoseDate.Value.DayNumber - today.DayNumber
                : null
        }).ToList();
    }

    public async Task<IReadOnlyList<VaccineRecordDto>> GetUpcomingForUserAsync(
        string? userId, bool isAdmin, bool isVeteriner, int? petId = null, int? withinDays = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var query = BuildScopedQuery(userId, isAdmin, isVeteriner, petId)
            .Where(v => v.NextDoseDate.HasValue && v.NextDoseDate.Value >= today);

        if (withinDays.HasValue)
        {
            var limit = today.AddDays(withinDays.Value);
            query = query.Where(v => v.NextDoseDate!.Value <= limit);
        }

        var items = await query
            .OrderBy(v => v.NextDoseDate)
            .Select(v => new
            {
                v.Id,
                v.PetId,
                PetName = v.Pet != null ? v.Pet.Name : string.Empty,
                PetSpecies = v.Pet != null ? v.Pet.Species : string.Empty,
                OwnerName = v.Pet != null && v.Pet.Owner != null ? v.Pet.Owner.FullName : string.Empty,
                v.VaccineName,
                v.DateGiven,
                v.NextDoseDate,
                v.Notes
            })
            .ToListAsync();

        return items.Select(v => new VaccineRecordDto
        {
            Id = v.Id,
            PetId = v.PetId,
            PetName = v.PetName,
            PetSpecies = v.PetSpecies,
            OwnerName = v.OwnerName,
            VaccineName = v.VaccineName,
            DateGiven = v.DateGiven,
            NextDoseDate = v.NextDoseDate,
            Notes = v.Notes,
            IsUpcoming = true,
            DaysUntilNextDose = v.NextDoseDate!.Value.DayNumber - today.DayNumber
        }).ToList();
    }

    public async Task<VaccineRecord?> GetByIdAsync(int id)
    {
        return await _db.VaccineRecords
            .AsNoTracking()
            .Include(v => v.Pet).ThenInclude(p => p!.Owner)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<bool> CanUserAccessPetVaccinesAsync(
        int petId, string? userId, bool isAdmin, bool isVeteriner, bool requireWrite)
    {
        if (isAdmin)
            return true;

        if (string.IsNullOrEmpty(userId))
            return false;

        if (isVeteriner)
        {
            // Veteriner yalnızca muayene/randevu yetkisi olan hayvanların aşı kayıtlarını yönetebilir
            var treatsPet = await _db.Appointments.AnyAsync(a =>
                a.PetId == petId &&
                a.Doctor != null &&
                a.Doctor.UserId == userId &&
                a.Status != AppointmentStatus.Rejected &&
                a.Status != AppointmentStatus.Cancelled);

            if (treatsPet)
                return true;
        }

        if (!requireWrite)
        {
            return await _db.Pets.AnyAsync(p => p.Id == petId && p.OwnerId == userId);
        }

        return false;
    }

    public async Task<IReadOnlyList<Pet>> GetAuthorizedPetsForWriteAsync(
        string? userId, bool isAdmin, bool isVeteriner)
    {
        var query = _db.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .AsQueryable();

        if (!isAdmin)
        {
            if (!isVeteriner || string.IsNullOrEmpty(userId))
                return [];

            query = query.Where(p => p.Appointments.Any(a =>
                a.Doctor != null &&
                a.Doctor.UserId == userId &&
                a.Status != AppointmentStatus.Rejected &&
                a.Status != AppointmentStatus.Cancelled));
        }

        return await query.OrderBy(p => p.Name).ToListAsync();
    }

    public async Task<ServiceResult<int>> CreateAsync(VaccineEditDto dto)
    {
        var validationError = await ValidateDatesAndPetAsync(dto);
        if (validationError != null)
            return ServiceResult<int>.Fail(validationError);

        var record = new VaccineRecord
        {
            PetId = dto.PetId,
            VaccineName = dto.VaccineName.Trim(),
            DateGiven = dto.DateGiven,
            NextDoseDate = dto.NextDoseDate,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
        };

        _db.VaccineRecords.Add(record);
        await _db.SaveChangesAsync();

        return ServiceResult<int>.Ok(record.Id, $"'{record.VaccineName}' aşı kaydı eklendi.");
    }

    public async Task<ServiceResult> UpdateAsync(int id, VaccineEditDto dto)
    {
        var record = await _db.VaccineRecords.FirstOrDefaultAsync(v => v.Id == id);
        if (record == null)
            return ServiceResult.Fail("Aşı kaydı bulunamadı.");

        var validationError = await ValidateDatesAndPetAsync(dto);
        if (validationError != null)
            return ServiceResult.Fail(validationError);

        record.PetId = dto.PetId;
        record.VaccineName = dto.VaccineName.Trim();
        record.DateGiven = dto.DateGiven;
        record.NextDoseDate = dto.NextDoseDate;
        record.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        await _db.SaveChangesAsync();
        return ServiceResult.Ok($"'{record.VaccineName}' aşı kaydı güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var record = await _db.VaccineRecords.FirstOrDefaultAsync(v => v.Id == id);
        if (record == null)
            return ServiceResult.Fail("Silinmek istenen aşı kaydı bulunamadı.");

        var name = record.VaccineName;
        _db.VaccineRecords.Remove(record);
        await _db.SaveChangesAsync();

        return ServiceResult.Ok($"'{name}' aşı kaydı silindi.");
    }

    private IQueryable<VaccineRecord> BuildScopedQuery(
        string? userId, bool isAdmin, bool isVeteriner, int? petId)
    {
        var query = _db.VaccineRecords
            .AsNoTracking()
            .Include(v => v.Pet).ThenInclude(p => p!.Owner)
            .AsQueryable();

        if (!isAdmin)
        {
            if (string.IsNullOrEmpty(userId))
                return query.Where(_ => false);

            query = query.Where(v =>
                (v.Pet != null && v.Pet.OwnerId == userId) ||
                (isVeteriner && v.Pet != null && v.Pet.Appointments.Any(a =>
                    a.Doctor != null &&
                    a.Doctor.UserId == userId &&
                    a.Status != AppointmentStatus.Rejected &&
                    a.Status != AppointmentStatus.Cancelled)));
        }

        if (petId.HasValue)
            query = query.Where(v => v.PetId == petId.Value);

        return query;
    }

    private async Task<string?> ValidateDatesAndPetAsync(VaccineEditDto dto)
    {
        if (!await _db.Pets.AnyAsync(p => p.Id == dto.PetId))
            return "Seçilen evcil hayvan bulunamadı.";

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (dto.DateGiven > today)
            return "Aşı tarihi gelecekte olamaz.";

        if (dto.NextDoseDate.HasValue && dto.NextDoseDate.Value < dto.DateGiven)
            return "Sonraki doz tarihi, aşı tarihinden önce olamaz.";

        return null;
    }
}
