using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Services.Implementations;

public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _db;

    public ClinicService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Clinic>> GetAllAsync()
    {
        return await _db.Clinics
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<Clinic?> GetByIdAsync(int id)
    {
        return await _db.Clinics
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<ServiceResult> UpdateAsync(ClinicUpdateDto dto)
    {
        if (dto.CloseTime <= dto.OpenTime)
            return ServiceResult.Fail("Kapanış saati açılış saatinden sonra olmalıdır.");

        var clinic = await _db.Clinics.FirstOrDefaultAsync(c => c.Id == dto.Id);
        if (clinic == null)
            return ServiceResult.Fail("Klinik kaydı bulunamadı.");

        clinic.Name = dto.Name.Trim();
        clinic.Address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim();
        clinic.Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();
        clinic.OpenTime = dto.OpenTime;
        clinic.CloseTime = dto.CloseTime;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Klinik bilgileri ve çalışma saatleri güncellendi.");
    }
}
