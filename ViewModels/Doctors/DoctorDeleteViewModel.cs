using VetKlinik.Models;

namespace VetKlinik.ViewModels.Doctors;

public class DoctorDeleteViewModel
{
    public Doctor Doctor { get; set; } = null!;
    public int AppointmentCount { get; set; }
    public bool CanDelete => AppointmentCount == 0;
}
