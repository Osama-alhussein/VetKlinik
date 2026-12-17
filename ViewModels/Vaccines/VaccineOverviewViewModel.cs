using VetKlinik.DTOs;

namespace VetKlinik.ViewModels.Vaccines;

public class VaccineOverviewViewModel
{
    public IReadOnlyList<VaccineRecordDto> Upcoming { get; set; } = [];
    public IReadOnlyList<VaccineRecordDto> History { get; set; } = [];
    public int? SelectedPetId { get; set; }
    public string? SelectedPetName { get; set; }
    public bool CanWrite { get; set; }
}
