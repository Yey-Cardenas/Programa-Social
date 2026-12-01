using Microsoft.AspNetCore.Authorization;
using System.Globalization;
using System.Security.Claims;

namespace Proyecto.Modules.Autenticacion;

public sealed class ComiteAccessHandler : AuthorizationHandler<ComiteAccessRequirement, int>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ComiteAccessRequirement requirement,
        int comiteId)
    {
        var tieneComite = int.TryParse(
            context.User.FindFirstValue(IdentityClaimTypes.ComiteId),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var comiteUsuario);
        if (context.User.IsInRole(IdentityRoles.PersonalSubGerencia)
            || (context.User.IsInRole(IdentityRoles.DirigenteComite)
                && tieneComite
                && comiteUsuario == comiteId))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
