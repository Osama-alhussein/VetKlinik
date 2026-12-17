using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Infrastructure;
using VetKlinik.Services.Implementations;

namespace VetKlinik.ViewModels.Pets;

public class PetFormViewModel : IValidatableObject
{
    public int Id { get; set; }
    public bool IsEdit => Id > 0;

    [Display(Name = "Sahibi")]
    public string? OwnerId { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Türü")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.1, 500, ErrorMessage = "Kilo 0,1 ile 500 kg arasında olmalıdır.")]
    [ModelBinder(BinderType = typeof(FlexibleDecimalModelBinder))]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; } = 1.0m;

    public string? ExistingPhotoPath { get; set; }

    [Display(Name = "Fotoğraf (İsteğe Bağlı)")]
    public IFormFile? Photo { get; set; }

    [Display(Name = "Mevcut Fotoğrafı Kaldır")]
    public bool RemovePhoto { get; set; }

    public SelectList? Owners { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (BirthDate > today)
        {
            yield return new ValidationResult(
                "Doğum tarihi gelecekte olamaz.",
                new[] { nameof(BirthDate) });
        }
        else if (BirthDate < today.AddYears(-50))
        {
            yield return new ValidationResult(
                "Lütfen geçerli bir doğum tarihi giriniz.",
                new[] { nameof(BirthDate) });
        }

        if (Photo != null && !LocalPhotoStorage.IsValidImage(Photo, out var photoError))
        {
            yield return new ValidationResult(photoError!, new[] { nameof(Photo) });
        }
    }
}
