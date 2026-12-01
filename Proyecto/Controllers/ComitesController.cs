using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Comites.Models;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Reportes.Services;
using System.Security.Claims;

namespace Proyecto.Controllers;

[Authorize(Roles = IdentityRoles.PersonalSubGerencia)]
public sealed class ComitesController(
    AppDbContext context,
    ReportCacheVersion reportCacheVersion) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var comites = await context.Comites.AsNoTracking()
            .OrderBy(comite => comite.Nombre)
            .ToListAsync(cancellationToken);
        return View(comites);
    }

    [HttpGet]
    public IActionResult Create() => View(new ComiteFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ComiteFormViewModel modelo,
        CancellationToken cancellationToken)
    {
        modelo.Nombre = modelo.Nombre.Trim();
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        if (await context.Comites.AnyAsync(
                comite => comite.Nombre == modelo.Nombre,
                cancellationToken))
        {
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe un comité con ese nombre.");
            return View(modelo);
        }

        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (usuarioId is null)
        {
            return Challenge();
        }

        var ahora = DateTimeOffset.UtcNow;
        var comite = new Comite
        {
            Nombre = modelo.Nombre,
            CreadoPorUsuarioId = usuarioId,
            CreadoUtc = ahora
        };
        context.Comites.Add(comite);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (EsViolacionDeUnicidad(exception))
        {
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe un comité con ese nombre.");
            return View(modelo);
        }
        reportCacheVersion.Invalidate();

        TempData["Mensaje"] = "El comité se creó correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var comite = await context.Comites.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (comite is null)
        {
            return NotFound();
        }

        return View(new ComiteFormViewModel { Nombre = comite.Nombre });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        ComiteFormViewModel modelo,
        CancellationToken cancellationToken)
    {
        modelo.Nombre = modelo.Nombre.Trim();
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var comite = await context.Comites
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (comite is null)
        {
            return NotFound();
        }

        if (await context.Comites.AnyAsync(
                item => item.Id != id && item.Nombre == modelo.Nombre,
                cancellationToken))
        {
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe un comité con ese nombre.");
            return View(modelo);
        }

        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (usuarioId is null)
        {
            return Challenge();
        }

        comite.Nombre = modelo.Nombre;
        comite.ActualizadoPorUsuarioId = usuarioId;
        comite.ActualizadoUtc = DateTimeOffset.UtcNow;
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (EsViolacionDeUnicidad(exception))
        {
            ModelState.AddModelError(nameof(modelo.Nombre), "Ya existe un comité con ese nombre.");
            return View(modelo);
        }
        reportCacheVersion.Invalidate();

        TempData["Mensaje"] = "El comité se actualizó correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
    {
        var comite = await context.Comites
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (comite is null)
        {
            return NotFound();
        }

        if (!comite.Activo)
        {
            return RedirectToAction(nameof(Index));
        }

        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (usuarioId is null)
        {
            return Challenge();
        }

        comite.Activo = false;
        comite.ActualizadoPorUsuarioId = usuarioId;
        comite.ActualizadoUtc = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        reportCacheVersion.Invalidate();

        TempData["Mensaje"] = "El comité se desactivó correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
