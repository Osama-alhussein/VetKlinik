namespace VetKlinik.DTOs;

public class PetListItemDto
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public decimal WeightKg { get; set; }
    public string? PhotoPath { get; set; }
    public int VaccineCount { get; set; }
}

public class PetCreateDto
{
    public string OwnerId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public decimal WeightKg { get; set; }
    public string? PhotoPath { get; set; }
}

public class PetUpdateDto
{
    public string? OwnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public decimal WeightKg { get; set; }
    public string? NewPhotoPath { get; set; }
    public bool RemovePhoto { get; set; }
}
