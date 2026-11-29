using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Staging.Entities;
using Proyecto.Modules.Staging.Interfaces;
using Proyecto.Modules.Staging.Models;
using Proyecto.Modules.Staging.Services;

namespace Proyecto.Controllers;

[Authorize(Roles = "PersonalSubGerencia")]
public sealed class ImportarController(
    IStagingService stagingService,
    UserManager<ApplicationUser> userManager,
    ILogger<ImportarController> logger) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var lotes = await stagingService.ListarLotesAsync(cancellationToken);
        return View(new ImportacionIndexViewModel { Lotes = lotes });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cargar(
        IFormFile? archivo,
        CancellationToken cancellationToken)
    {
        if (archivo is null)
        {
            TempData["Error"] = "Seleccione un archivo CSV.";
            return RedirectToAction(nameof(Index));
        }

        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return Challenge();
        }

        try
        {
            await using var stream = archivo.OpenReadStream();
            var lote = await stagingService.CargarAsync(
                stream,
                archivo.FileName,
                archivo.Length,
                usuario.Id,
                cancellationToken);
            TempData["Mensaje"] = $"Se cargó el lote {lote.Id}. Revise las filas antes de aprobar.";
            return RedirectToAction(nameof(Lote), new { id = lote.Id });
        }
        catch (ImportacionCsvException exception)
        {
            TempData["Error"] = exception.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    public async Task<IActionResult> Lote(
        int id,
        EstadoFilaImportacion? estado,
        int pagina = 1,
        CancellationToken cancellationToken = default)
    {
        var lote = await stagingService.ObtenerRevisionAsync(
            id,
            estado,
            pagina,
            cancellationToken);
        return lote is null ? NotFound() : View(lote);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aprobar(int id, CancellationToken cancellationToken)
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return Challenge();
        }

        try
        {
            var resultado = await stagingService.AprobarAsync(id, usuario.Id, cancellationToken);
            if (resultado.ImportacionRealizada)
            {
                logger.LogInformation(
                    "Lote de importación {LoteId} aprobado por {UsuarioId}: {Importadas} importadas y {Omitidas} omitidas.",
                    id,
                    usuario.Id,
                    resultado.Importadas,
                    resultado.Omitidas);
                TempData["ResumenImportacion"] =
                    $"{resultado.Importadas} importadas, {resultado.Omitidas} omitidas.";
            }
            else if (resultado.YaAprobado)
            {
                logger.LogInformation(
                    "Se solicitó aprobar nuevamente el lote {LoteId}, ya aprobado. Resultado original: {Importadas} importadas y {Omitidas} omitidas.",
                    id,
                    resultado.Importadas,
                    resultado.Omitidas);
                TempData["ResumenImportacion"] =
                    $"Este lote ya estaba aprobado: {resultado.Importadas} importadas, {resultado.Omitidas} omitidas.";
            }
            else
            {
                TempData["Error"] = "El lote ya no está disponible para aprobación.";
            }
        }
        catch (ImportacionCsvException exception)
        {
            logger.LogWarning(exception, "No se pudo aprobar el lote de importación {LoteId}.", id);
            TempData["Error"] = exception.Message;
        }

        return RedirectToAction(nameof(Lote), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Descartar(int id, CancellationToken cancellationToken)
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return Challenge();
        }

        var descartado = await stagingService.DescartarAsync(id, usuario.Id, cancellationToken);
        TempData[descartado ? "Mensaje" : "Error"] = descartado
            ? "El lote fue descartado y sus filas de staging se eliminaron."
            : "El lote ya no está disponible para descartar.";
        return RedirectToAction(nameof(Index));
    }
}
