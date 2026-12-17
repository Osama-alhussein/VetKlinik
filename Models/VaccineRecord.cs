using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class VaccineRecord : IValidatableObject
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly DateGiven { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Bir Sonraki Doz Tarihi")]
    public DateOnly? NextDoseDate { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateGiven > DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Aşı tarihi gelecekte olamaz.",
                new[] { nameof(DateGiven) });

        if (NextDoseDate.HasValue && NextDoseDate.Value < DateGiven)
            yield return new ValidationResult("Sonraki doz tarihi, aşı tarihinden önce olamaz.",
                new[] { nameof(NextDoseDate) });
    }
}
