using VetKlinik.DTOs;

namespace VetKlinik.ViewModels.Dashboard;

public class AdminDashboardViewModel
{
    public int TotalUsers { get; set; }
    public int TotalPets { get; set; }
    public int TotalVeterinarians { get; set; }
    public int TotalServices { get; set; }
    public int TotalAppointments { get; set; }
    public int PendingAppointments { get; set; }
    public IReadOnlyList<AppointmentListItemDto> RecentPendingAppointments { get; set; } = [];
}
