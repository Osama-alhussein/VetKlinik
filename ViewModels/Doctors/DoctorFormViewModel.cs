using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models;

namespace VetKlinik.ViewModels.Doctors;

public class DoctorFormViewModel : IValidatableObject
{
    public int Id { get; set; }
    public bool IsEdit => Id > 0;

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [Display(Name = "Telefon")]
    public string? PhoneNumber { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Giriş Şifresi")]
    public string? Password { get; set; }

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SelectedSpecialtyIds { get; set; } = [];

    [StringLength(250, ErrorMessage = "Yeni uzmanlık alanları en fazla 250 karakter olabilir.")]
    [Display(Name = "Yeni Uzmanlık Alanı Ekle (virgülle ayırabilirsiniz)")]
    public string? NewSpecialties { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = [];

    public SelectList? Clinics { get; set; }
    public IReadOnlyList<Specialty> AvailableSpecialties { get; set; } = [];
    public IReadOnlyList<Service> AvailableServices { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IsEdit && string.IsNullOrWhiteSpace(Password))
        {
            yield return new ValidationResult(
                "Yeni veteriner hesabı için giriş şifresi zorunludur.",
                new[] { nameof(Password) });
        }
    }
}
