using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.ViewModels.Appointments;

/// <summary>Randevuyu yeniden planlama formu (hayvan değiştirilemez; hizmet, hekim ve zaman değiştirilebilir).</summary>
public class AppointmentEditViewModel : IValidatableObject
{
    public int Id { get; set; }

    // Yalnızca görüntüleme için; nullable olduğundan formdan gönderilmese de doğrulamayı bozmaz
    [Display(Name = "Evcil Hayvan")]
    public string? PetName { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Veteriner Hizmeti")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int DoctorId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly Date { get; set; }

    [Required(ErrorMessage = "Randevu saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    public SelectList? Services { get; set; }
    public SelectList? Doctors { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Date < DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Geçmiş bir tarih için randevu alınamaz.",
                new[] { nameof(Date) });
        }
    }
}
