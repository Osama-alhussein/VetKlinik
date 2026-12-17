using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using VetKlinik.Models;

namespace VetKlinik.Authorization;

/// <summary>Randevular için rol ve sahiplik/atama bazlı kaynak yetkilendirmesi.</summary>
public class AppointmentAuthorizationHandler : AuthorizationHandler<OperationAuthorizationRequirement, Appointment>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Appointment resource)
    {
        if (context.User.IsInRole(Roles.Admin))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Task.CompletedTask;

        var isPetOwner = context.User.IsInRole(Roles.Uye) && resource.Pet?.OwnerId == userId;
        var isAssignedVet = context.User.IsInRole(Roles.Veteriner) && resource.Doctor?.UserId == userId;

        if (requirement.Name == AppointmentOperations.Read.Name)
        {
            if (isPetOwner || isAssignedVet)
                context.Succeed(requirement);
        }
        else if (requirement.Name == AppointmentOperations.Edit.Name)
        {
            if (isPetOwner)
                context.Succeed(requirement);
        }
        else if (requirement.Name == AppointmentOperations.Cancel.Name)
        {
            if (isPetOwner)
                context.Succeed(requirement);
        }
        else if (requirement.Name == AppointmentOperations.Manage.Name)
        {
            if (isAssignedVet)
                context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
