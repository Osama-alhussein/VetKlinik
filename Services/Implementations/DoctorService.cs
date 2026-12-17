using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Services.Implementations;

public class DoctorService : IDoctorService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public DoctorService(ApplicationDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<DoctorListItemDto>> GetDoctorsForUserAsync(
        string? userId, bool isAdmin, bool isVeteriner)
    {
        var query = _db.Doctors
            .AsNoTracking()
            .Include(d => d.Clinic)
            .Include(d => d.User)
            .Include(d => d.Specialties)
            .Include(d => d.Services)
            .Include(d => d.Availabilities)
            .AsQueryable();

        if (isAdmin)
        {
            // Yönetici tüm veteriner hekimleri görür
        }
        else if (isVeteriner && !string.IsNullOrEmpty(userId))
        {
            // Veteriner hekim yalnızca kendi profil bilgilerine erişir
            query = query.Where(d => d.UserId == userId);
        }
        else
        {
            // Üyeler yalnızca müsaitlik takvimi tanımlı aktif veterinerleri görür
            query = query.Where(d => d.Availabilities.Any());
        }

        return await query
            .OrderBy(d => d.FullName)
            .Select(d => new DoctorListItemDto
            {
                Id = d.Id,
                ClinicId = d.ClinicId,
                ClinicName = d.Clinic != null ? d.Clinic.Name : string.Empty,
                UserId = d.UserId,
                FullName = d.FullName,
                Email = d.User != null ? (d.User.Email ?? string.Empty) : string.Empty,
                PhoneNumber = d.User != null ? d.User.PhoneNumber : null,
                Specialties = d.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
                Services = d.Services.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
                AvailabilityCount = d.Availabilities.Count
            })
            .ToListAsync();
    }

    public async Task<Doctor?> GetByIdAsync(int id)
    {
        return await _db.Doctors
            .AsNoTracking()
            .Include(d => d.Clinic)
            .Include(d => d.User)
            .Include(d => d.Specialties.OrderBy(s => s.Name))
            .Include(d => d.Services.OrderBy(s => s.Name))
            .Include(d => d.Availabilities.OrderBy(a => a.Day).ThenBy(a => a.StartTime))
            .FirstOrDefaultAsync(d => d.Id == id);
    }

    public async Task<Doctor?> GetByUserIdAsync(string userId)
    {
        return await _db.Doctors
            .AsNoTracking()
            .Include(d => d.Clinic)
            .Include(d => d.User)
            .Include(d => d.Specialties.OrderBy(s => s.Name))
            .Include(d => d.Services.OrderBy(s => s.Name))
            .Include(d => d.Availabilities.OrderBy(a => a.Day).ThenBy(a => a.StartTime))
            .FirstOrDefaultAsync(d => d.UserId == userId);
    }

    public async Task<IReadOnlyList<Specialty>> GetAllSpecialtiesAsync()
    {
        return await _db.Specialties.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
    }

    public async Task<IReadOnlyList<Service>> GetAllServicesAsync()
    {
        return await _db.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .OrderBy(s => s.Name)
            .ToListAsync();
    }

    public async Task<int> GetAppointmentCountAsync(int doctorId)
    {
        return await _db.Appointments.CountAsync(a => a.DoctorId == doctorId);
    }

    public async Task<ServiceResult<int>> CreateAsync(DoctorCreateDto dto)
    {
        if (!await _db.Clinics.AnyAsync(c => c.Id == dto.ClinicId))
            return ServiceResult<int>.Fail("Seçilen klinik bulunamadı.");

        var email = dto.Email.Trim();
        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser != null)
            return ServiceResult<int>.Fail("Bu e-posta adresi zaten başka bir kullanıcı tarafından kullanılıyor.");

        var fullName = dto.FullName.Trim();
        var phone = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var user = new AppUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                PhoneNumber = phone,
                EmailConfirmed = true
            };

            var createUserResult = await _userManager.CreateAsync(user, dto.Password);
            if (!createUserResult.Succeeded)
                return ServiceResult<int>.Fail(string.Join(" ", createUserResult.Errors.Select(e => e.Description)));

            var roleResult = await _userManager.AddToRoleAsync(user, Roles.Veteriner);
            if (!roleResult.Succeeded)
                return ServiceResult<int>.Fail(string.Join(" ", roleResult.Errors.Select(e => e.Description)));

            var specialties = await ResolveSpecialtiesAsync(dto.SpecialtyIds, dto.NewSpecialties);
            var services = await _db.Services
                .Where(s => dto.ServiceIds.Contains(s.Id))
                .ToListAsync();

            var doctor = new Doctor
            {
                ClinicId = dto.ClinicId,
                UserId = user.Id,
                FullName = fullName,
                Specialties = specialties,
                Services = services
            };

            _db.Doctors.Add(doctor);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return ServiceResult<int>.Ok(doctor.Id, $"'{doctor.FullName}' veteriner hekim olarak eklendi.");
        }
        catch (Exception)
        {
            await tx.RollbackAsync();
            return ServiceResult<int>.Fail("Veteriner hekim oluşturulurken bir veritabanı hatası oluştu.");
        }
    }

    public async Task<ServiceResult> UpdateAsync(int id, DoctorUpdateDto dto)
    {
        var doctor = await _db.Doctors
            .Include(d => d.User)
            .Include(d => d.Specialties)
            .Include(d => d.Services)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (doctor == null || doctor.User == null)
            return ServiceResult.Fail("Veteriner hekim kaydı bulunamadı.");

        if (!await _db.Clinics.AnyAsync(c => c.Id == dto.ClinicId))
            return ServiceResult.Fail("Seçilen klinik bulunamadı.");

        var email = dto.Email.Trim();
        if (!string.Equals(doctor.User.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            var otherUser = await _userManager.FindByEmailAsync(email);
            if (otherUser != null && otherUser.Id != doctor.UserId)
                return ServiceResult.Fail("Bu e-posta adresi zaten başka bir kullanıcı tarafından kullanılıyor.");

            var emailResult = await _userManager.SetEmailAsync(doctor.User, email);
            if (!emailResult.Succeeded)
                return ServiceResult.Fail(string.Join(" ", emailResult.Errors.Select(e => e.Description)));

            var userNameResult = await _userManager.SetUserNameAsync(doctor.User, email);
            if (!userNameResult.Succeeded)
                return ServiceResult.Fail(string.Join(" ", userNameResult.Errors.Select(e => e.Description)));
        }

        var fullName = dto.FullName.Trim();
        doctor.FullName = fullName;
        doctor.ClinicId = dto.ClinicId;
        doctor.User.FullName = fullName;
        doctor.User.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();

        var updateUserResult = await _userManager.UpdateAsync(doctor.User);
        if (!updateUserResult.Succeeded)
            return ServiceResult.Fail(string.Join(" ", updateUserResult.Errors.Select(e => e.Description)));

        var specialties = await ResolveSpecialtiesAsync(dto.SpecialtyIds, dto.NewSpecialties);
        doctor.Specialties.Clear();
        foreach (var sp in specialties)
            doctor.Specialties.Add(sp);

        var services = await _db.Services
            .Where(s => dto.ServiceIds.Contains(s.Id))
            .ToListAsync();
        doctor.Services.Clear();
        foreach (var srv in services)
            doctor.Services.Add(srv);

        await _db.SaveChangesAsync();
        return ServiceResult.Ok($"'{doctor.FullName}' bilgileri güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var doctor = await _db.Doctors
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (doctor == null)
            return ServiceResult.Fail("Silinmek istenen veteriner hekim bulunamadı.");

        var hasAppointments = await _db.Appointments.AnyAsync(a => a.DoctorId == id);
        if (hasAppointments)
        {
            return ServiceResult.Fail(
                "Bu veteriner hekime bağlı geçmiş veya aktif randevular bulunduğu için silinemez.");
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var doctorName = doctor.FullName;
            var linkedUser = doctor.User;

            _db.Doctors.Remove(doctor);
            await _db.SaveChangesAsync();

            if (linkedUser != null)
            {
                var hasPets = await _db.Pets.AnyAsync(p => p.OwnerId == linkedUser.Id);
                var isAdmin = await _userManager.IsInRoleAsync(linkedUser, Roles.Admin);
                if (!hasPets && !isAdmin)
                {
                    await _userManager.DeleteAsync(linkedUser);
                }
                else
                {
                    await _userManager.RemoveFromRoleAsync(linkedUser, Roles.Veteriner);
                }
            }

            await tx.CommitAsync();
            return ServiceResult.Ok($"'{doctorName}' kaydı silindi.");
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync();
            return ServiceResult.Fail("Veritabanı ilişkileri nedeniyle bu veteriner hekim silinemiyor.");
        }
    }

    public async Task<ServiceResult> AddAvailabilityAsync(DoctorAvailabilityCreateDto dto)
    {
        if (dto.EndTime <= dto.StartTime)
            return ServiceResult.Fail("Bitiş saati başlangıç saatinden sonra olmalıdır.");

        var doctor = await _db.Doctors
            .Include(d => d.Clinic)
            .Include(d => d.Availabilities)
            .FirstOrDefaultAsync(d => d.Id == dto.DoctorId);

        if (doctor == null)
            return ServiceResult.Fail("Veteriner hekim bulunamadı.");

        if (doctor.Clinic != null &&
            (dto.StartTime < doctor.Clinic.OpenTime || dto.EndTime > doctor.Clinic.CloseTime))
        {
            return ServiceResult.Fail(
                $"Müsaitlik saati klinik çalışma saatleri ({doctor.Clinic.OpenTime:HH:mm} - {doctor.Clinic.CloseTime:HH:mm}) içinde olmalıdır.");
        }

        var overlaps = doctor.Availabilities.Any(a =>
            a.Day == dto.Day &&
            a.StartTime < dto.EndTime &&
            a.EndTime > dto.StartTime);

        if (overlaps)
            return ServiceResult.Fail("Bu gün için girilen saat aralığı mevcut bir müsaitlik dilimiyle çakışıyor.");

        doctor.Availabilities.Add(new DoctorAvailability
        {
            DoctorId = doctor.Id,
            Day = dto.Day,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime
        });

        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Müsaitlik saat aralığı eklendi.");
    }

    public async Task<ServiceResult> DeleteAvailabilityAsync(int doctorId, int availabilityId)
    {
        var slot = await _db.DoctorAvailabilities
            .FirstOrDefaultAsync(a => a.Id == availabilityId && a.DoctorId == doctorId);

        if (slot == null)
            return ServiceResult.Fail("Müsaitlik kaydı bulunamadı.");

        _db.DoctorAvailabilities.Remove(slot);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Müsaitlik saat aralığı silindi.");
    }

    private async Task<List<Specialty>> ResolveSpecialtiesAsync(
        IReadOnlyList<int> selectedIds, string? newSpecialtiesRaw)
    {
        var result = new List<Specialty>();

        if (selectedIds.Count > 0)
        {
            var existingSelected = await _db.Specialties
                .Where(s => selectedIds.Contains(s.Id))
                .ToListAsync();
            result.AddRange(existingSelected);
        }

        if (!string.IsNullOrWhiteSpace(newSpecialtiesRaw))
        {
            var names = newSpecialtiesRaw
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase);

            foreach (var name in names)
            {
                if (name.Length > 80) continue;

                var existing = await _db.Specialties
                    .FirstOrDefaultAsync(s => s.Name.ToLower() == name.ToLower());

                if (existing != null)
                {
                    if (result.All(r => r.Id != existing.Id))
                        result.Add(existing);
                }
                else if (result.All(r => !r.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                {
                    var created = new Specialty { Name = name };
                    _db.Specialties.Add(created);
                    result.Add(created);
                }
            }
        }

        return result;
    }
}
