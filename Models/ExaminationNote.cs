using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>Tamamlanan veya onaylanan randevu için hekimin girdiği muayene notu (1-1).</summary>
public class ExaminationNote
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string Notes { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Tanı en fazla 500 karakter olabilir.")]
    [Display(Name = "Tanı / Teşhis")]
    public string? Diagnosis { get; set; }

    [StringLength(1000, ErrorMessage = "Tedavi / Reçete en fazla 1000 karakter olabilir.")]
    [Display(Name = "Tedavi / Reçete")]
    public string? Prescription { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Güncellenme Tarihi")]
    public DateTime? UpdatedAt { get; set; }
}
