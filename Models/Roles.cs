namespace VetKlinik.Models;

/// <summary>Rol adları tek yerde tutulur: [Authorize(Roles = Roles.Admin)]</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";

    public static readonly string[] All = [Admin, Veteriner, Uye];
}
