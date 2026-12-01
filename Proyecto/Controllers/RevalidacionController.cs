using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Revalidacion.Interfaces;
using Proyecto.Modules.Revalidacion.Models;
using System.Security.Claims;

namespace Proyecto.Controllers;

[Authorize(Roles = IdentityRoles.DirigenteComite + "," + IdentityRoles.PersonalSubGerencia)]
public sealed class RevalidacionController(
    AppDbContext context,
    IRevalidacionService revalidacionService,
    IConfiguration configuration,
    IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? comiteId, CancellationToken cancellationToken)
    {
        var (esPersonal, alcance) = await ObtenerAlcanceAsync();
        if (!esPersonal && !alcance.HasValue)
        {
            return Forbid();
        }

        var filtro = esPersonal ? comiteId : alcance;
        var comites = esPersonal
            ? await context.Comites.AsNoTracking()
                .OrderBy(item => item.Nombre)
                .Select(item => new SelectListItem(item.Nombre, item.Id.ToString()))
                .ToListAsync(cancellationToken)
            : [];
        return View(new RevalidacionIndexViewModel
        {
            Pendientes = await revalidacionService.ObtenerPendientesAsync(filtro, cancellationToken),
            BeneficiariosActivos = environment.IsDevelopment() && esPersonal
                ? await revalidacionService.ObtenerBeneficiariosActivosAsync(filtro, cancellationToken)
                : [],
            Comites = comites,
            ComiteId = filtro,
            EsPersonal = esPersonal,
            PuedeSimular = environment.IsDevelopment() && esPersonal,
            Meses = configuration.GetValue("Revalidacion:Meses", 6),
            DiasGracia = configuration.GetValue("Revalidacion:DiasGracia", 30)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revalidar(int id, CancellationToken cancellationToken)
    {
        var (esPersonal, alcance) = await ObtenerAlcanceAsync();
        if (!esPersonal && !alcance.HasValue)
        {
            return Forbid();
        }
        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (usuarioId is null)
        {
            return Challenge();
        }

        if (!await revalidacionService.RevalidarAsync(
            id,
            usuarioId,
            esPersonal ? null : alcance,
            cancellationToken))
        {
            TempData["Error"] = "La revalidación ya no está pendiente o el beneficiario no pertenece a su comité.";
        }
        else
        {
            TempData["Mensaje"] = "La revalidación quedó registrada.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = IdentityRoles.PersonalSubGerencia)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> InactivarPorFaltaRevalidacion(
        int id,
        CancellationToken cancellationToken)
    {
        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (usuarioId is null)
        {
            return Challenge();
        }

        if (!await revalidacionService.InactivarPorFaltaRevalidacionAsync(
            id,
            usuarioId,
            null,
            cancellationToken))
        {
            TempData["Error"] = "El beneficiario todavía no supera el período de gracia o ya fue inactivado.";
        }
        else
        {
            TempData["Mensaje"] = "El beneficiario fue inactivado por falta de revalidación.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = IdentityRoles.PersonalSubGerencia)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SimularVencimiento(
        int[] beneficiarioIds,
        int? comiteId,
        CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }
        if (beneficiarioIds.Length == 0 || beneficiarioIds.Length > 20)
        {
            TempData["Error"] = "Seleccione entre 1 y 20 beneficiarios para simular el vencimiento.";
            return RedirectToAction(nameof(Index), new { comiteId });
        }
        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (usuarioId is null)
        {
            return Challenge();
        }

        try
        {
            var total = await revalidacionService.SimularVencimientoAsync(
                beneficiarioIds,
                usuarioId,
                cancellationToken);
            TempData["Mensaje"] = $"Se simuló el vencimiento de {total} beneficiario(s).";
        }
        catch (ArgumentException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Index), new { comiteId });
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
