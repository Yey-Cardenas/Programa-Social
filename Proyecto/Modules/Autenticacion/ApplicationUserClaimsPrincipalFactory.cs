using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Proyecto.Modules.Autenticacion.Entities;

namespace Proyecto.Modules.Autenticacion;

public sealed class ApplicationUserClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(
            IdentityClaimTypes.ComiteId,
            user.ComiteId?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty));
        identity.AddClaim(new Claim(IdentityClaimTypes.Activo, user.Activo.ToString()));
        identity.AddClaim(new Claim(
            IdentityClaimTypes.DebeCambiarContrasena,
            user.DebeCambiarContrasena.ToString()));
        return identity;
    }
}
