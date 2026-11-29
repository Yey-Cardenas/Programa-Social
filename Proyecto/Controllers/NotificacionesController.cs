using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Notificaciones.Interfaces;
using Proyecto.Modules.Notificaciones.Models;

namespace Proyecto.Controllers;

[Authorize(Roles = IdentityRoles.DirigenteComite + "," + IdentityRoles.PersonalSubGerencia)]
public sealed class NotificacionesController(
    INotificacionesService notificacionesService,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var (esPersonal, comiteId) = await ObtenerAlcanceAsync();
        if (!esPersonal && !comiteId.HasValue)
        {
            return Forbid();
        }

        return View(new NotificacionesIndexViewModel
        {
            Notificaciones = await notificacionesService.ListarAsync(
                esPersonal ? null : comiteId,
                cancellationToken)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reintentar(int id, CancellationToken cancellationToken)
    {
        var (esPersonal, comiteId) = await ObtenerAlcanceAsync();
        if (!esPersonal && !comiteId.HasValue)
        {
            return Forbid();
        }
        if (!await notificacionesService.ReintentarAsync(
            id,
            esPersonal ? null : comiteId,
            cancellationToken))
        {
            TempData["Error"] = "La notificación no está disponible para reintento.";
        }
        else
        {
            TempData["Mensaje"] = "Se procesó el reintento de la notificación.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<(bool EsPersonal, int? ComiteId)> ObtenerAlcanceAsync()
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return (false, null);
        }
        if (await userManager.IsInRoleAsync(usuario, IdentityRoles.PersonalSubGerencia))
        {
            return (true, null);
        }
        return await userManager.IsInRoleAsync(usuario, IdentityRoles.DirigenteComite)
            ? (false, usuario.ComiteId ?? 0)
            : (false, null);
    }
}
