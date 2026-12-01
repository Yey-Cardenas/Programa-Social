using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Duplicados.Interfaces;

namespace Proyecto.Controllers;

[Authorize(Roles = IdentityRoles.PersonalSubGerencia)]
public sealed class AlertasController(
    IAlertasDuplicadosService alertasService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await alertasService.ListarAsync(cancellationToken));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> ConfirmarDuplicado(
        int id,
        CancellationToken cancellationToken) =>
        ResolverAsync(
            id,
            alertasService.ConfirmarDuplicadoAsync,
            "El duplicado fue confirmado.",
            cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DescartarFalsoPositivo(
        int id,
        CancellationToken cancellationToken) =>
        ResolverAsync(
            id,
            alertasService.DescartarFalsoPositivoAsync,
            "La alerta se descartó como falso positivo.",
            cancellationToken);

    private async Task<IActionResult> ResolverAsync(
        int alertaId,
        Func<int, string, CancellationToken, Task<bool>> resolver,
        string mensajeExito,
        CancellationToken cancellationToken)
    {
        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (usuarioId is null)
        {
            return Challenge();
        }

        if (!await resolver(alertaId, usuarioId, cancellationToken))
        {
            TempData["Error"] = "La alerta ya fue resuelta o no existe.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Mensaje"] = mensajeExito;
        return RedirectToAction(nameof(Index));
    }
}
