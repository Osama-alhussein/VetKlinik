using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Doctor
{
    public int Id { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    /// <summary>Veterinerin giriş yapabilmesi için Identity hesabı (1-1).</summary>
    public string UserId { get; set; } = string.Empty;
    public AppUser? User { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Uzmanlık Alanları")]
    public ICollection<Specialty> Specialties { get; set; } = new List<Specialty>();

    [Display(Name = "Verebildiği Hizmetler")]
    public ICollection<Service> Services { get; set; } = new List<Service>();

    public ICollection<DoctorAvailability> Availabilities { get; set; } = new List<DoctorAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
