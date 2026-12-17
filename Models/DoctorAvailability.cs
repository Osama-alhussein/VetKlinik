using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>Haftalık tekrar eden müsaitlik aralığı (örn. Pazartesi 09:00-12:00).</summary>
public class DoctorAvailability : IValidatableObject
{
    public int Id { get; set; }

    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Day { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç")]
    public TimeOnly StartTime { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Bitiş")]
    public TimeOnly EndTime { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
            yield return new ValidationResult("Bitiş saati başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(EndTime) });
    }
}
