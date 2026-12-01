using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Identity;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Autenticacion.Entities;

namespace Proyecto.Modules.Autenticacion.Filters;

public sealed class AccountStateFilter(SignInManager<ApplicationUser> signInManager)
    : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            await next();
            return;
        }

        var principal = context.HttpContext.User;
        if (!bool.TryParse(principal.FindFirst(IdentityClaimTypes.Activo)?.Value, out var activo)
            || !activo)
        {
            await signInManager.SignOutAsync();
            context.Result = new ChallengeResult();
            return;
        }

        var controlador = context.RouteData.Values["controller"]?.ToString();
        var accion = context.RouteData.Values["action"]?.ToString();
        var puedeAcceder = controlador == "Account"
            && accion is nameof(Proyecto.Controllers.AccountController.ChangePassword)
                or nameof(Proyecto.Controllers.AccountController.Logout);
        if (bool.TryParse(
                principal.FindFirst(IdentityClaimTypes.DebeCambiarContrasena)?.Value,
                out var debeCambiarContrasena)
            && debeCambiarContrasena
            && !puedeAcceder)
        {
            context.Result = new RedirectToActionResult(
                nameof(Proyecto.Controllers.AccountController.ChangePassword),
                "Account",
                routeValues: null);
            return;
        }

        await next();
    }
}
