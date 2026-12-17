using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels.Admin;

public class EditUserRolesViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public IList<string> AvailableRoles { get; set; } = [];

    [Display(Name = "Roller")]
    public List<string> SelectedRoles { get; set; } = [];
}
