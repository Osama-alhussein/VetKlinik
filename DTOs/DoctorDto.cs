namespace VetKlinik.DTOs;

public class DoctorListItemDto
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public IReadOnlyList<string> Specialties { get; set; } = [];
    public IReadOnlyList<string> Services { get; set; } = [];
    public int AvailabilityCount { get; set; }
}

public class DoctorCreateDto
{
    public int ClinicId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Password { get; set; } = string.Empty;
    public IReadOnlyList<int> SpecialtyIds { get; set; } = [];
    public string? NewSpecialties { get; set; }
    public IReadOnlyList<int> ServiceIds { get; set; } = [];
}

public class DoctorUpdateDto
{
    public int ClinicId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public IReadOnlyList<int> SpecialtyIds { get; set; } = [];
    public string? NewSpecialties { get; set; }
    public IReadOnlyList<int> ServiceIds { get; set; } = [];
}

public class DoctorAvailabilityCreateDto
{
    public int DoctorId { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}
