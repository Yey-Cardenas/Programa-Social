using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Revalidacion.Interfaces;
using Proyecto.Modules.Revalidacion.Models;

namespace Proyecto.Controllers;

[Authorize(Roles = IdentityRoles.DirigenteComite + "," + IdentityRoles.PersonalSubGerencia)]
public sealed class RevalidacionController(
    AppDbContext context,
    IRevalidacionService revalidacionService,
    UserManager<ApplicationUser> userManager,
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
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return Challenge();
        }

        if (!await revalidacionService.RevalidarAsync(
            id,
            usuario.Id,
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
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return Challenge();
        }

        if (!await revalidacionService.InactivarPorFaltaRevalidacionAsync(
            id,
            usuario.Id,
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
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return Challenge();
        }

        try
        {
            var total = await revalidacionService.SimularVencimientoAsync(
                beneficiarioIds,
                usuario.Id,
                cancellationToken);
            TempData["Mensaje"] = $"Se simuló el vencimiento de {total} beneficiario(s).";
        }
        catch (ArgumentException exception)
        {
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Index), new { comiteId });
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
