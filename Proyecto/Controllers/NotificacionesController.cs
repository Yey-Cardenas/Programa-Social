using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Proyecto.Modules.Autenticacion;
using System.Security.Claims;
using Proyecto.Modules.Notificaciones.Interfaces;
using Proyecto.Modules.Notificaciones.Models;

namespace Proyecto.Controllers;

[Authorize(Roles = IdentityRoles.DirigenteComite + "," + IdentityRoles.PersonalSubGerencia)]
public sealed class NotificacionesController(
    INotificacionesService notificacionesService) : Controller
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

    private Task<(bool EsPersonal, int? ComiteId)> ObtenerAlcanceAsync()
    {
        if (User.IsInRole(IdentityRoles.PersonalSubGerencia))
        {
            return Task.FromResult<(bool EsPersonal, int? ComiteId)>((true, null));
        }

        if (!User.IsInRole(IdentityRoles.DirigenteComite))
        {
            return Task.FromResult<(bool EsPersonal, int? ComiteId)>((false, null));
        }

        var comite = User.FindFirstValue(IdentityClaimTypes.ComiteId);
        var comiteId = int.TryParse(
            comite,
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out var parsedComiteId)
            ? parsedComiteId
            : 0;
        return Task.FromResult<(bool EsPersonal, int? ComiteId)>((false, comiteId));
    }
}
