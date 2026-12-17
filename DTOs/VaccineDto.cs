namespace VetKlinik.DTOs;

public class VaccineRecordDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string PetSpecies { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly DateGiven { get; set; }
    public DateOnly? NextDoseDate { get; set; }
    public string? Notes { get; set; }
    public bool IsUpcoming { get; set; }
    public int? DaysUntilNextDose { get; set; }
}

public class VaccineEditDto
{
    public int PetId { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly DateGiven { get; set; }
    public DateOnly? NextDoseDate { get; set; }
    public string? Notes { get; set; }
}
