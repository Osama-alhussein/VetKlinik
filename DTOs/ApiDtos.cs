namespace VetKlinik.DTOs;

public class VeterinarianApiDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public IReadOnlyList<string> Specialties { get; set; } = [];
    public IReadOnlyList<string> Services { get; set; } = [];
    public IReadOnlyList<string> WeeklyAvailability { get; set; } = [];
}

public class AvailableVeterinarianApiDto
{
    public int DoctorId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public IReadOnlyList<string> AvailableSlots { get; set; } = [];
}

public class VaccineItemApiDto
{
    public int Id { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly DateGiven { get; set; }
    public DateOnly? NextDoseDate { get; set; }
    public string? Notes { get; set; }
    public int? DaysUntilNextDose { get; set; }
}

public class PetVaccinationReportDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public IReadOnlyList<VaccineItemApiDto> History { get; set; } = [];
    public IReadOnlyList<VaccineItemApiDto> Upcoming { get; set; } = [];
}

public class AppointmentReportItemDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int TotalCount { get; set; }
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public int CompletedCount { get; set; }
    public int RejectedCount { get; set; }
    public int CancelledCount { get; set; }
}

public class ServiceRevenueItemDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int AppointmentCount { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class RevenueReportDto
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int TotalAppointmentsCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public IReadOnlyList<ServiceRevenueItemDto> ByService { get; set; } = [];
}
