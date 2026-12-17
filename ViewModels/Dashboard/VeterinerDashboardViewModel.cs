using VetKlinik.DTOs;

namespace VetKlinik.ViewModels.Dashboard;

public class VeterinerDashboardViewModel
{
    public string DoctorName { get; set; } = string.Empty;
    public int AssignedAppointmentsCount { get; set; }
    public int PendingApprovalsCount { get; set; }
    public int UpcomingAppointmentsCount { get; set; }
    public IReadOnlyList<AppointmentListItemDto> PendingAppointments { get; set; } = [];
    public IReadOnlyList<AppointmentListItemDto> UpcomingAppointments { get; set; } = [];
}
