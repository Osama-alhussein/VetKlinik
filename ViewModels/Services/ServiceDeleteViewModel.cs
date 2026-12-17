using VetKlinik.Models;

namespace VetKlinik.ViewModels.Services;

public class ServiceDeleteViewModel
{
    public Service Service { get; set; } = null!;
    public int AppointmentCount { get; set; }
    public int DoctorCount { get; set; }
    public bool CanDelete => AppointmentCount == 0 && DoctorCount == 0;
}
