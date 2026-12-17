using VetKlinik.Models;

namespace VetKlinik.DTOs;

public class AppointmentCreateDto
{
    public int PetId { get; set; }
    public int ServiceId { get; set; }
    public int DoctorId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
}

public class AppointmentRescheduleDto
{
    public int ServiceId { get; set; }
    public int DoctorId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
}

public class AvailableSlotDto
{
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string Display => $"{StartTime:HH:mm} - {EndTime:HH:mm}";
}

public class DoctorOptionDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
}

public class AppointmentListItemDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public AppointmentStatus Status { get; set; }
}
