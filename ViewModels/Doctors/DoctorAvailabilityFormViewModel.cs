using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels.Doctors;

public class DoctorAvailabilityFormViewModel : IValidatableObject
{
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public TimeOnly ClinicOpenTime { get; set; }
    public TimeOnly ClinicCloseTime { get; set; }
    public IReadOnlyList<DoctorAvailability> ExistingSlots { get; set; } = [];

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek Day { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new TimeOnly(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; } = new TimeOnly(12, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(EndTime) });
        }
    }
}
