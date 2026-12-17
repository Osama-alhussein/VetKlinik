using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.ViewModels.Vaccines;

public class VaccineRecordFormViewModel : IValidatableObject
{
    public int Id { get; set; }
    public bool IsEdit => Id > 0;

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşı tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly DateGiven { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    [Display(Name = "Bir Sonraki Doz Tarihi")]
    public DateOnly? NextDoseDate { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar (İsteğe Bağlı)")]
    public string? Notes { get; set; }

    public SelectList? Pets { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (DateGiven > today)
        {
            yield return new ValidationResult(
                "Aşı tarihi gelecekte olamaz.",
                new[] { nameof(DateGiven) });
        }

        if (NextDoseDate.HasValue && NextDoseDate.Value < DateGiven)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi, aşı tarihinden önce olamaz.",
                new[] { nameof(NextDoseDate) });
        }
    }
}
