using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public enum AppointmentStatus
{
    [Display(Name = "Bekliyor")] Pending = 0,
    [Display(Name = "Onaylandı")] Approved = 1,
    [Display(Name = "Reddedildi")] Rejected = 2,
    [Display(Name = "Tamamlandı")] Completed = 3,
    [Display(Name = "İptal Edildi")] Cancelled = 4
}

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime StartTime { get; set; }

    /// <summary>Çakışma sorgusu SQL'e çevrilebilsin diye hesaplanmış değil, sütun olarak saklanır.</summary>
    [Display(Name = "Bitiş")]
    public DateTime EndTime { get; set; }

    /// <summary>Randevu anındaki hizmet süresi (hizmet sonradan değişse bile geçmiş kayıt bozulmaz).</summary>
    [Display(Name = "Süre (dk)")]
    public int DurationMinutes { get; set; }

    /// <summary>Randevu anındaki hizmet ücreti (anlık görüntü).</summary>
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    public ExaminationNote? ExaminationNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
