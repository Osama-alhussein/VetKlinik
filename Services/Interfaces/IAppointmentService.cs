using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services.Common;

namespace VetKlinik.Services.Interfaces;

public interface IAppointmentService
{
    Task<IReadOnlyList<AppointmentListItemDto>> GetAppointmentsForUserAsync(
        string? userId, bool isAdmin, bool isVeteriner, bool isUye);

    Task<Appointment?> GetByIdAsync(int id);

    Task<IReadOnlyList<DoctorOptionDto>> GetAvailableDoctorsForServiceAsync(int serviceId);

    Task<IReadOnlyList<AvailableSlotDto>> GetAvailableSlotsAsync(
        int serviceId, int doctorId, DateOnly date);

    Task<ServiceResult<int>> CreateAsync(
        AppointmentCreateDto dto, string? currentUserId, bool isAdmin);

    Task<ServiceResult> UpdateStatusAsync(
        int appointmentId,
        AppointmentStatus newStatus,
        string? examinationNoteText = null,
        string? diagnosis = null,
        string? prescription = null);

    Task<ServiceResult> CancelAsync(int appointmentId);

    /// <summary>Randevuyu yeniden planlar (hizmet, hekim, tarih/saat). Yeni randevu ile aynı iş kuralları uygulanır.</summary>
    Task<ServiceResult> RescheduleAsync(
        int appointmentId, AppointmentRescheduleDto dto, string? currentUserId, bool isAdmin);

    /// <summary>Randevuyu kalıcı olarak siler (yalnızca Admin kullanımı için; yetki kontrolü controller'dadır).</summary>
    Task<ServiceResult> DeleteAsync(int appointmentId);
}
