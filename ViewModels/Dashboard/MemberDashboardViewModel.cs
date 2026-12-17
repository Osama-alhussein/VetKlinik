using VetKlinik.DTOs;

namespace VetKlinik.ViewModels.Dashboard;

public class MemberDashboardViewModel
{
    public int RegisteredPetsCount { get; set; }
    public int UpcomingAppointmentsCount { get; set; }
    public int UpcomingVaccinationsCount { get; set; }
    public IReadOnlyList<PetListItemDto> Pets { get; set; } = [];
    public IReadOnlyList<AppointmentListItemDto> UpcomingAppointments { get; set; } = [];
    public IReadOnlyList<VaccineRecordDto> UpcomingVaccinations { get; set; } = [];
}
