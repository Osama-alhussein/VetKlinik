using System.Data;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;
using VetKlinik.Services.Interfaces;

namespace VetKlinik.Services.Implementations;

public class AppointmentService : IAppointmentService
{
    private readonly ApplicationDbContext _db;

    public AppointmentService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AppointmentListItemDto>> GetAppointmentsForUserAsync(
        string? userId, bool isAdmin, bool isVeteriner, bool isUye)
    {
        var query = _db.Appointments
            .AsNoTracking()
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Doctor)
            .Include(a => a.Service)
            .AsQueryable();

        if (!isAdmin)
        {
            if (string.IsNullOrEmpty(userId))
                return [];

            query = query.Where(a =>
                (isVeteriner && a.Doctor != null && a.Doctor.UserId == userId) ||
                (isUye && a.Pet != null && a.Pet.OwnerId == userId));
        }

        return await query
            .OrderByDescending(a => a.StartTime)
            .Select(a => new AppointmentListItemDto
            {
                Id = a.Id,
                PetId = a.PetId,
                PetName = a.Pet != null ? a.Pet.Name : string.Empty,
                OwnerName = a.Pet != null && a.Pet.Owner != null ? a.Pet.Owner.FullName : string.Empty,
                ServiceId = a.ServiceId,
                ServiceName = a.Service != null ? a.Service.Name : string.Empty,
                DoctorId = a.DoctorId,
                DoctorName = a.Doctor != null ? a.Doctor.FullName : string.Empty,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                DurationMinutes = a.DurationMinutes,
                Price = a.Price,
                Status = a.Status
            })
            .ToListAsync();
    }

    public async Task<Appointment?> GetByIdAsync(int id)
    {
        return await _db.Appointments
            .AsNoTracking()
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Doctor).ThenInclude(d => d!.Clinic)
            .Include(a => a.Service)
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<IReadOnlyList<DoctorOptionDto>> GetAvailableDoctorsForServiceAsync(int serviceId)
    {
        return await _db.Doctors
            .AsNoTracking()
            .Where(d => d.Availabilities.Any() && d.Services.Any(s => s.Id == serviceId && s.IsActive))
            .OrderBy(d => d.FullName)
            .Select(d => new DoctorOptionDto
            {
                Id = d.Id,
                FullName = d.FullName,
                ClinicName = d.Clinic != null ? d.Clinic.Name : string.Empty
            })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<AvailableSlotDto>> GetAvailableSlotsAsync(
        int serviceId, int doctorId, DateOnly date)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (date < today)
            return [];

        var service = await _db.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        if (service == null)
            return [];

        var doctor = await _db.Doctors
            .AsNoTracking()
            .Include(d => d.Clinic)
            .Include(d => d.Services)
            .Include(d => d.Availabilities)
            .FirstOrDefaultAsync(d => d.Id == doctorId);

        if (doctor == null || doctor.Services.All(s => s.Id != serviceId))
            return [];

        var dayAvailabilities = doctor.Availabilities
            .Where(a => a.Day == date.DayOfWeek)
            .OrderBy(a => a.StartTime)
            .ToList();

        if (dayAvailabilities.Count == 0)
            return [];

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var existingAppointments = await _db.Appointments
            .AsNoTracking()
            .Where(a =>
                a.DoctorId == doctorId &&
                a.StartTime >= dayStart &&
                a.StartTime < dayEnd &&
                a.Status != AppointmentStatus.Rejected &&
                a.Status != AppointmentStatus.Cancelled)
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync();

        var now = DateTime.Now;
        var duration = service.DurationMinutes;
        var slots = new List<AvailableSlotDto>();

        foreach (var avail in dayAvailabilities)
        {
            var effectiveStart = avail.StartTime;
            var effectiveEnd = avail.EndTime;

            if (doctor.Clinic != null)
            {
                if (doctor.Clinic.OpenTime > effectiveStart)
                    effectiveStart = doctor.Clinic.OpenTime;
                if (doctor.Clinic.CloseTime < effectiveEnd)
                    effectiveEnd = doctor.Clinic.CloseTime;
            }

            if (effectiveEnd <= effectiveStart)
                continue;

            var cursor = date.ToDateTime(effectiveStart);
            var windowEnd = date.ToDateTime(effectiveEnd);

            // Ardışık yerleştirme: her aday hizmet süresi kadar ilerler (09:00-09:20, 09:20-09:40, ...).
            // Mevcut bir randevu ile çakışırsa imleç o randevunun bitişine atlar, böylece
            // boşluk kalmaz ve birbiriyle çakışan seçenekler listelenmez.
            while (cursor.AddMinutes(duration) <= windowEnd)
            {
                var candidateEnd = cursor.AddMinutes(duration);

                var conflicting = existingAppointments
                    .Where(a => a.StartTime < candidateEnd && a.EndTime > cursor)
                    .OrderByDescending(a => a.EndTime)
                    .FirstOrDefault();

                if (conflicting != null)
                {
                    cursor = conflicting.EndTime; // her zaman ileri gider (EndTime > cursor)
                    continue;
                }

                if (cursor > now)
                {
                    slots.Add(new AvailableSlotDto
                    {
                        StartTime = TimeOnly.FromDateTime(cursor),
                        EndTime = TimeOnly.FromDateTime(candidateEnd)
                    });
                }

                cursor = candidateEnd;
            }
        }

        return slots;
    }

    /// <summary>Doğrulanmış hizmet, hekim ve zaman aralığı bilgisi.</summary>
    private sealed record ScheduleCheck(Service Service, Doctor Doctor, DateTime Start, DateTime End);

    /// <summary>
    /// Hizmet, hekimin hizmeti verebilmesi, geçmiş tarih, klinik çalışma saatleri ve hekim müsaitliği
    /// kurallarını denetler. Yeni randevu ve yeniden planlama aynı kuralları kullanır (iş kuralı tek yerde).
    /// </summary>
    private async Task<(ScheduleCheck? Check, string? Error)> ValidateScheduleAsync(
        int serviceId, int doctorId, DateOnly date, TimeOnly startTime)
    {
        // Hizmet kontrolü
        var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == serviceId);
        if (service == null || !service.IsActive)
            return (null, "Seçilen hizmet bulunamadı veya şu anda aktif değil.");

        // Veteriner hekim ve hizmet yetkinliği kontrolü
        var doctor = await _db.Doctors
            .Include(d => d.Clinic)
            .Include(d => d.Services)
            .Include(d => d.Availabilities)
            .FirstOrDefaultAsync(d => d.Id == doctorId);

        if (doctor == null)
            return (null, "Seçilen veteriner hekim bulunamadı.");

        if (doctor.ClinicId != service.ClinicId || doctor.Services.All(s => s.Id != service.Id))
            return (null, "Seçilen veteriner hekim bu hizmeti vermemektedir.");

        // Tarih ve saat geçerliliği (geçmiş tarih/saat ve gün aşımı engeli)
        var requestedStart = date.ToDateTime(startTime);
        if (requestedStart <= DateTime.Now)
            return (null, "Geçmiş bir tarih veya saat için randevu alınamaz.");

        var requestedEnd = requestedStart.AddMinutes(service.DurationMinutes);
        if (DateOnly.FromDateTime(requestedEnd) != date)
            return (null, "Randevu süresi gün sonunu aşamaz.");

        var reqStartTimeOnly = TimeOnly.FromDateTime(requestedStart);
        var reqEndTimeOnly = TimeOnly.FromDateTime(requestedEnd);

        // Klinik çalışma saatleri kontrolü
        if (doctor.Clinic != null &&
            (reqStartTimeOnly < doctor.Clinic.OpenTime || reqEndTimeOnly > doctor.Clinic.CloseTime))
        {
            return (null,
                $"Randevu saati klinik çalışma saatleri ({doctor.Clinic.OpenTime:HH:mm} - {doctor.Clinic.CloseTime:HH:mm}) dışında.");
        }

        // Veteriner hekimin haftalık müsaitlik kontrolü (tam hizmet süresi sığmalı)
        var fitsAvailability = doctor.Availabilities.Any(a =>
            a.Day == date.DayOfWeek &&
            a.StartTime <= reqStartTimeOnly &&
            a.EndTime >= reqEndTimeOnly);

        if (!fitsAvailability)
        {
            return (null,
                "Seçilen tarih ve saat aralığı (hizmet süresi dahil) veteriner hekimin müsaitlik saatleri içinde değildir.");
        }

        return (new ScheduleCheck(service, doctor, requestedStart, requestedEnd), null);
    }

    /// <summary>
    /// Hekim veya evcil hayvan için çakışan bir randevu varsa kullanıcıya gösterilecek nedeni döndürür,
    /// yoksa null. Yeniden planlamada randevunun kendisi çakışma sayılmaz (excludeAppointmentId).
    /// </summary>
    private async Task<string?> FindConflictMessageAsync(
        int doctorId, int petId, DateTime start, DateTime end, int excludeAppointmentId = 0)
    {
        var doctorConflict = await _db.Appointments.AnyAsync(a =>
            a.Id != excludeAppointmentId &&
            a.DoctorId == doctorId &&
            a.Status != AppointmentStatus.Rejected &&
            a.Status != AppointmentStatus.Cancelled &&
            a.StartTime < end &&
            a.EndTime > start);

        if (doctorConflict)
        {
            return $"Seçilen saat aralığı ({start:HH:mm} - {end:HH:mm}), veteriner hekimin başka bir randevusu ile çakışmaktadır.";
        }

        var petConflict = await _db.Appointments.AnyAsync(a =>
            a.Id != excludeAppointmentId &&
            a.PetId == petId &&
            a.Status != AppointmentStatus.Rejected &&
            a.Status != AppointmentStatus.Cancelled &&
            a.StartTime < end &&
            a.EndTime > start);

        if (petConflict)
            return "Bu evcil hayvanın seçilen saat aralığında başka bir randevusu bulunmaktadır.";

        return null;
    }

    public async Task<ServiceResult<int>> CreateAsync(
        AppointmentCreateDto dto, string? currentUserId, bool isAdmin)
    {
        if (string.IsNullOrEmpty(currentUserId))
            return ServiceResult<int>.Fail("Kullanıcı oturumu doğrulanamadı.");

        // 1) Evcil hayvan ve sahiplik kontrolü
        var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == dto.PetId);
        if (pet == null)
            return ServiceResult<int>.Fail("Seçilen evcil hayvan bulunamadı.");

        if (!isAdmin && pet.OwnerId != currentUserId)
            return ServiceResult<int>.Fail("Yalnızca kendi evcil hayvanlarınız için randevu oluşturabilirsiniz.");

        // 2-6) Hizmet, hekim, tarih, klinik saatleri ve müsaitlik kuralları (ortak doğrulama)
        var (schedule, scheduleError) = await ValidateScheduleAsync(
            dto.ServiceId, dto.DoctorId, dto.Date, dto.StartTime);
        if (schedule == null)
            return ServiceResult<int>.Fail(scheduleError ?? "Randevu zamanı doğrulanamadı.");

        // 7) Çakışma kontrolü ve kayıt (Serializable transaction ile eşzamanlılık koruması)
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var conflict = await FindConflictMessageAsync(dto.DoctorId, dto.PetId, schedule.Start, schedule.End);
            if (conflict != null)
            {
                await tx.RollbackAsync();
                return ServiceResult<int>.Fail(conflict);
            }

            var appointment = new Appointment
            {
                PetId = pet.Id,
                ServiceId = schedule.Service.Id,
                DoctorId = schedule.Doctor.Id,
                StartTime = schedule.Start,
                EndTime = schedule.End,
                DurationMinutes = schedule.Service.DurationMinutes,
                Price = schedule.Service.Price,
                Status = AppointmentStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _db.Appointments.Add(appointment);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return ServiceResult<int>.Ok(
                appointment.Id,
                $"Randevunuz {schedule.Start:yyyy-MM-dd HH:mm} için 'Bekliyor' durumunda oluşturuldu.");
        }
        catch (Exception)
        {
            await tx.RollbackAsync();
            return ServiceResult<int>.Fail("Randevu kaydedilirken bir hata oluştu. Lütfen tekrar deneyin.");
        }
    }

    public async Task<ServiceResult> UpdateStatusAsync(
        int appointmentId,
        AppointmentStatus newStatus,
        string? examinationNoteText = null,
        string? diagnosis = null,
        string? prescription = null)
    {
        var appointment = await _db.Appointments
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null)
            return ServiceResult.Fail("Randevu kaydı bulunamadı.");

        if (newStatus is not (AppointmentStatus.Approved or AppointmentStatus.Rejected or AppointmentStatus.Completed))
            return ServiceResult.Fail("Geçersiz randevu durumu seçildi.");

        if (appointment.Status is AppointmentStatus.Cancelled or AppointmentStatus.Rejected)
            return ServiceResult.Fail("İptal edilmiş veya reddedilmiş bir randevunun durumu değiştirilemez.");

        if (appointment.Status == AppointmentStatus.Completed && newStatus != AppointmentStatus.Completed)
            return ServiceResult.Fail("Tamamlanmış bir randevu tekrar onay/red durumuna alınamaz.");

        appointment.Status = newStatus;

        if (!string.IsNullOrWhiteSpace(examinationNoteText))
        {
            if (appointment.ExaminationNote == null)
            {
                appointment.ExaminationNote = new ExaminationNote
                {
                    AppointmentId = appointment.Id,
                    Notes = examinationNoteText.Trim(),
                    Diagnosis = string.IsNullOrWhiteSpace(diagnosis) ? null : diagnosis.Trim(),
                    Prescription = string.IsNullOrWhiteSpace(prescription) ? null : prescription.Trim(),
                    CreatedAt = DateTime.UtcNow
                };
            }
            else
            {
                appointment.ExaminationNote.Notes = examinationNoteText.Trim();
                appointment.ExaminationNote.Diagnosis = string.IsNullOrWhiteSpace(diagnosis) ? null : diagnosis.Trim();
                appointment.ExaminationNote.Prescription = string.IsNullOrWhiteSpace(prescription) ? null : prescription.Trim();
                appointment.ExaminationNote.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Randevu durumu güncellendi.");
    }

    public async Task<ServiceResult> CancelAsync(int appointmentId)
    {
        var appointment = await _db.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (appointment == null)
            return ServiceResult.Fail("Randevu kaydı bulunamadı.");

        if (appointment.Status is AppointmentStatus.Completed or AppointmentStatus.Rejected or AppointmentStatus.Cancelled)
            return ServiceResult.Fail("Bu randevu mevcut durumunda iptal edilemez.");

        appointment.Status = AppointmentStatus.Cancelled;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Randevunuz iptal edildi.");
    }

    public async Task<ServiceResult> RescheduleAsync(
        int appointmentId, AppointmentRescheduleDto dto, string? currentUserId, bool isAdmin)
    {
        if (string.IsNullOrEmpty(currentUserId))
            return ServiceResult.Fail("Kullanıcı oturumu doğrulanamadı.");

        var appointment = await _db.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null)
            return ServiceResult.Fail("Randevu kaydı bulunamadı.");

        if (!isAdmin && appointment.Pet?.OwnerId != currentUserId)
            return ServiceResult.Fail("Yalnızca kendi randevularınızı düzenleyebilirsiniz.");

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Approved))
            return ServiceResult.Fail("Yalnızca 'Bekliyor' veya 'Onaylandı' durumundaki randevular düzenlenebilir.");

        // Yeni randevu ile aynı doğrulama kuralları
        var (schedule, scheduleError) = await ValidateScheduleAsync(
            dto.ServiceId, dto.DoctorId, dto.Date, dto.StartTime);
        if (schedule == null)
            return ServiceResult.Fail(scheduleError ?? "Randevu zamanı doğrulanamadı.");

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            // Randevunun kendisi çakışma sayılmaz
            var conflict = await FindConflictMessageAsync(
                dto.DoctorId, appointment.PetId, schedule.Start, schedule.End, appointment.Id);
            if (conflict != null)
            {
                await tx.RollbackAsync();
                return ServiceResult.Fail(conflict);
            }

            appointment.ServiceId = schedule.Service.Id;
            appointment.DoctorId = schedule.Doctor.Id;
            appointment.StartTime = schedule.Start;
            appointment.EndTime = schedule.End;
            appointment.DurationMinutes = schedule.Service.DurationMinutes;
            appointment.Price = schedule.Service.Price;
            appointment.Status = AppointmentStatus.Pending; // Değişiklik sonrası yeniden onay gerekir

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return ServiceResult.Ok(
                $"Randevu {schedule.Start:yyyy-MM-dd HH:mm} için güncellendi ve yeniden onaya gönderildi.");
        }
        catch (Exception)
        {
            await tx.RollbackAsync();
            return ServiceResult.Fail("Randevu güncellenirken bir hata oluştu. Lütfen tekrar deneyin.");
        }
    }

    public async Task<ServiceResult> DeleteAsync(int appointmentId)
    {
        var appointment = await _db.Appointments
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null)
            return ServiceResult.Fail("Randevu kaydı bulunamadı.");

        try
        {
            _db.Appointments.Remove(appointment);
            await _db.SaveChangesAsync();
            return ServiceResult.Ok("Randevu kaydı silindi.");
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Fail("Veritabanı ilişkileri nedeniyle bu randevu silinemiyor.");
        }
    }
}