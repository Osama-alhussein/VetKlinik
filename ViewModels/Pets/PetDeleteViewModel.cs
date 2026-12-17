using VetKlinik.Models;

namespace VetKlinik.ViewModels.Pets;

public class PetDeleteViewModel
{
    public Pet Pet { get; set; } = null!;
    public int AppointmentCount { get; set; }
    public int VaccineCount { get; set; }
    public bool CanDelete => AppointmentCount == 0;
}
