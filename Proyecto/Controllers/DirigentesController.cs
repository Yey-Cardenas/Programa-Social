using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Autenticacion.Models;
using Proyecto.Modules.Autenticacion.Services;

namespace Proyecto.Controllers;

[Authorize(Roles = IdentityRoles.PersonalSubGerencia)]
public sealed class DirigentesController(
    AppDbContext context,
    UserManager<ApplicationUser> userManager,
    DirigenteAccountService dirigenteAccountService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var dirigentes = await userManager.GetUsersInRoleAsync(IdentityRoles.DirigenteComite);
        var ids = dirigentes.Select(dirigente => dirigente.Id).ToArray();
        var lista = await context.Users.AsNoTracking()
            .Include(usuario => usuario.Comite)
            .Where(usuario => ids.Contains(usuario.Id))
            .OrderBy(usuario => usuario.UserName)
            .ToListAsync(cancellationToken);
        return View(lista);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var modelo = new DirigenteCreateViewModel();
        await PrepararFormularioAsync(modelo, cancellationToken);
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        DirigenteCreateViewModel modelo,
        CancellationToken cancellationToken)
    {
        if (modelo.ComiteId.HasValue
            && !await context.Comites.AnyAsync(
                comite => comite.Id == modelo.ComiteId && comite.Activo,
                cancellationToken))
        {
            ModelState.AddModelError(nameof(modelo.ComiteId), "Seleccione un comité activo.");
        }

        if (!ModelState.IsValid)
        {
            await PrepararFormularioAsync(modelo, cancellationToken);
            return View(modelo);
        }

        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (actorId is null)
        {
            return Challenge();
        }

        var resultado = await dirigenteAccountService.CrearAsync(
            modelo.Usuario,
            modelo.Correo,
            modelo.ComiteId!.Value,
            actorId,
            cancellationToken);
        if (!resultado.Resultado.Succeeded)
        {
            AgregarErrores(resultado.Resultado);
            await PrepararFormularioAsync(modelo, cancellationToken);
            return View(modelo);
        }

        TempData["ContrasenaTemporal"] = resultado.ContrasenaTemporal;
        TempData["ContrasenaTemporalUsuario"] = resultado.Usuario?.UserName;
        TempData["Mensaje"] = "La cuenta de dirigente se creó correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestablecerContrasena(
        string id,
        CancellationToken cancellationToken)
    {
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (actorId is null)
        {
            return Challenge();
        }

        var resultado = await dirigenteAccountService.RestablecerContrasenaAsync(
            id,
            actorId,
            cancellationToken);
        if (!resultado.Resultado.Succeeded)
        {
            TempData["Error"] = string.Join(
                " ",
                resultado.Resultado.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Index));
        }

        TempData["ContrasenaTemporal"] = resultado.ContrasenaTemporal;
        TempData["ContrasenaTemporalUsuario"] =
            (await userManager.FindByIdAsync(id))?.UserName;
        TempData["Mensaje"] = "Se restableció la contraseña. El dirigente deberá cambiarla al ingresar.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(string id, CancellationToken cancellationToken)
    {
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (actorId is null)
        {
            return Challenge();
        }

        var resultado = await dirigenteAccountService.DesactivarAsync(
            id,
            actorId,
            cancellationToken);
        if (!resultado.Succeeded)
        {
            TempData["Error"] = string.Join(
                " ",
                resultado.Errors.Select(error => error.Description));
        }
        else
        {
            TempData["Mensaje"] = "La cuenta del dirigente se desactivó correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PrepararFormularioAsync(
        DirigenteCreateViewModel modelo,
        CancellationToken cancellationToken)
    {
        modelo.Comites = await context.Comites.AsNoTracking()
            .Where(comite => comite.Activo)
            .OrderBy(comite => comite.Nombre)
            .Select(comite => new SelectListItem(comite.Nombre, comite.Id.ToString()))
            .ToListAsync(cancellationToken);
    }

    private void AgregarErrores(IdentityResult resultado)
    {
        foreach (var error in resultado.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
