using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Services.Implementations;

public class VeterinaryServiceCatalog : IVeterinaryServiceCatalog
{
    private readonly ApplicationDbContext _db;

    public VeterinaryServiceCatalog(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ServiceListItemDto>> GetServicesForUserAsync(
        string? userId, bool isAdmin, bool isVeteriner)
    {
        var query = _db.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .AsQueryable();

        if (isAdmin)
        {
            // Yönetici tüm aktif ve pasif hizmetleri görür
        }
        else if (isVeteriner && !string.IsNullOrEmpty(userId))
        {
            // Veteriner yalnızca kendi çalışma alanına atanan hizmetleri görür
            query = query.Where(s => s.Doctors.Any(d => d.UserId == userId));
        }
        else
        {
            // Üyeler yalnızca müsait/aktif hizmetleri görür
            query = query.Where(s => s.IsActive);
        }

        return await query
            .OrderBy(s => s.Clinic!.Name)
            .ThenBy(s => s.Name)
            .Select(s => new ServiceListItemDto
            {
                Id = s.Id,
                ClinicId = s.ClinicId,
                ClinicName = s.Clinic != null ? s.Clinic.Name : string.Empty,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive
            })
            .ToListAsync();
    }

    public async Task<Service?> GetByIdAsync(int id)
    {
        return await _db.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<bool> CanVeterinerAccessServiceAsync(int serviceId, string userId)
    {
        return await _db.Services
            .AsNoTracking()
            .AnyAsync(s => s.Id == serviceId && s.Doctors.Any(d => d.UserId == userId));
    }

    public async Task<(int AppointmentCount, int DoctorCount)> GetDependencyCountsAsync(int serviceId)
    {
        var appointmentCount = await _db.Appointments.CountAsync(a => a.ServiceId == serviceId);
        var doctorCount = await _db.Doctors.CountAsync(d => d.Services.Any(s => s.Id == serviceId));
        return (appointmentCount, doctorCount);
    }

    public async Task<ServiceResult<int>> CreateAsync(ServiceEditDto dto)
    {
        var clinicExists = await _db.Clinics.AnyAsync(c => c.Id == dto.ClinicId);
        if (!clinicExists)
            return ServiceResult<int>.Fail("Seçilen klinik bulunamadı.");

        var normalizedName = dto.Name.Trim();
        var duplicate = await _db.Services
            .AnyAsync(s => s.ClinicId == dto.ClinicId && s.Name.ToLower() == normalizedName.ToLower());
        if (duplicate)
            return ServiceResult<int>.Fail("Bu klinikte aynı isimde bir hizmet zaten mevcut.");

        var service = new Service
        {
            ClinicId = dto.ClinicId,
            Name = normalizedName,
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            DurationMinutes = dto.DurationMinutes,
            Price = dto.Price,
            IsActive = dto.IsActive
        };

        _db.Services.Add(service);
        await _db.SaveChangesAsync();

        return ServiceResult<int>.Ok(service.Id, $"'{service.Name}' hizmeti başarıyla eklendi.");
    }

    public async Task<ServiceResult> UpdateAsync(int id, ServiceEditDto dto)
    {
        var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service == null)
            return ServiceResult.Fail("Hizmet kaydı bulunamadı.");

        var clinicExists = await _db.Clinics.AnyAsync(c => c.Id == dto.ClinicId);
        if (!clinicExists)
            return ServiceResult.Fail("Seçilen klinik bulunamadı.");

        var normalizedName = dto.Name.Trim();
        var duplicate = await _db.Services
            .AnyAsync(s => s.Id != id && s.ClinicId == dto.ClinicId && s.Name.ToLower() == normalizedName.ToLower());
        if (duplicate)
            return ServiceResult.Fail("Bu klinikte aynı isimde başka bir hizmet zaten mevcut.");

        service.ClinicId = dto.ClinicId;
        service.Name = normalizedName;
        service.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        service.DurationMinutes = dto.DurationMinutes;
        service.Price = dto.Price;
        service.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok($"'{service.Name}' hizmeti güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var service = await _db.Services
            .Include(s => s.Doctors)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service == null)
            return ServiceResult.Fail("Silinmek istenen hizmet bulunamadı.");

        var hasAppointments = await _db.Appointments.AnyAsync(a => a.ServiceId == id);
        if (hasAppointments)
        {
            return ServiceResult.Fail(
                "Bu hizmete bağlı geçmiş veya aktif randevular bulunduğu için silinemez. " +
                "Yeni randevuları kapatmak için hizmeti pasif duruma getirebilirsiniz.");
        }

        if (service.Doctors.Count > 0)
        {
            return ServiceResult.Fail(
                $"Bu hizmet şu anda {service.Doctors.Count} veteriner hekime atanmış durumdadır. " +
                "İlişkili hekim atamalarını korumak için silme engellendi; hizmeti pasif duruma getirebilirsiniz.");
        }

        try
        {
            _db.Services.Remove(service);
            await _db.SaveChangesAsync();
            return ServiceResult.Ok($"'{service.Name}' hizmeti silindi.");
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Fail("Veritabanı ilişkileri nedeniyle bu hizmet silinemiyor.");
        }
    }
}
