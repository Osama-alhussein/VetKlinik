using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace VetKlinik.Authorization;

/// <summary>Yetkilendirme politika ve kaynak işlem adları.</summary>
public static class Policies
{
    public const string AdminOnly = "AdminOnly";
    public const string VeterinerOnly = "VeterinerOnly";
    public const string UyeOnly = "UyeOnly";
    public const string VeterinerOrAdmin = "VeterinerOrAdmin";
    public const string AuthenticatedUser = "AuthenticatedUser";
    public const string McpAccess = "McpAccess";
}

public static class PetOperations
{
    public static readonly OperationAuthorizationRequirement Read = new() { Name = nameof(Read) };
    public static readonly OperationAuthorizationRequirement Modify = new() { Name = nameof(Modify) };
}

public static class AppointmentOperations
{
    public static readonly OperationAuthorizationRequirement Read = new() { Name = nameof(Read) };
    public static readonly OperationAuthorizationRequirement Edit = new() { Name = nameof(Edit) };
    public static readonly OperationAuthorizationRequirement Cancel = new() { Name = nameof(Cancel) };
    public static readonly OperationAuthorizationRequirement Manage = new() { Name = nameof(Manage) };
}
