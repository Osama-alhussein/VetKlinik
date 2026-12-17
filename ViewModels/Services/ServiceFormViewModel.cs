using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Infrastructure;

namespace VetKlinik.ViewModels.Services;

public class ServiceFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int DurationMinutes { get; set; } = 30;

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(0, 1000000, ErrorMessage = "Ücret 0 ile 1.000.000 arasında olmalıdır.")]
    [ModelBinder(BinderType = typeof(FlexibleDecimalModelBinder))]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Aktif (Randevuya Açık)")]
    public bool IsActive { get; set; } = true;

    public SelectList? Clinics { get; set; }
}
