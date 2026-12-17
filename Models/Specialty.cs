using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Specialty
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı adı zorunludur.")]
    [StringLength(80, ErrorMessage = "En fazla 80 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Name { get; set; } = string.Empty;

    public ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();
}
