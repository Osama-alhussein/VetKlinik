using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels.Clinics;

public class ClinicEditViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "Adres en fazla 250 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string? Address { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Açılış Saati")]
    public TimeOnly OpenTime { get; set; } = new TimeOnly(9, 0);

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly CloseTime { get; set; } = new TimeOnly(18, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CloseTime <= OpenTime)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(CloseTime) });
        }
    }
}
