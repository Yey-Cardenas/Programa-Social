using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Reportes.Interfaces;
using Proyecto.Modules.Reportes.Models;

namespace Proyecto.Controllers;

[Authorize(Roles = IdentityRoles.DirigenteComite + "," + IdentityRoles.PersonalSubGerencia)]
public sealed class ReportesController(
    AppDbContext context,
    IReportesService reportesService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Cobertura(
        int? comiteId,
        CancellationToken cancellationToken)
    {
        var alcance = ResolverAlcance(comiteId);
        if (alcance.EsDirigente && !alcance.ComiteId.HasValue)
        {
            return Forbid();
        }

        var reporte = await reportesService.ObtenerCoberturaAsync(
            alcance.ComiteId,
            cancellationToken);
        var comites = alcance.EsDirigente
            ? []
            : await context.Comites.AsNoTracking()
                .OrderBy(comite => comite.Nombre)
                .Select(comite => new SelectListItem(comite.Nombre, comite.Id.ToString()))
                .ToListAsync(cancellationToken);

        return View(new CoberturaViewModel
        {
            ComiteId = alcance.ComiteId,
            EsDirigente = alcance.EsDirigente,
            Comites = comites,
            PorComite = reporte.PorComite,
            PorPrograma = reporte.PorPrograma
        });
    }

    [HttpGet]
    public async Task<IActionResult> CoberturaCsv(
        int? comiteId,
        CancellationToken cancellationToken)
    {
        var alcance = ResolverAlcance(comiteId);
        if (alcance.EsDirigente && !alcance.ComiteId.HasValue)
        {
            return Forbid();
        }

        var reporte = await reportesService.ObtenerCoberturaAsync(
            alcance.ComiteId,
            cancellationToken);
        var csv = new StringBuilder();
        csv.AppendLine("Tipo,Comité,Programa,Activos,Inactivos");

        foreach (var comite in reporte.PorComite)
        {
            csv.Append(CampoCsv("Comité")).Append(',')
                .Append(CampoCsv(comite.Comite)).Append(',')
                .Append(CampoCsv(string.Empty)).Append(',')
                .Append(comite.Activos.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(comite.Inactivos.ToString(CultureInfo.InvariantCulture)).AppendLine();
        }

        foreach (var programa in reporte.PorPrograma)
        {
            csv.Append(CampoCsv("Programa")).Append(',')
                .Append(CampoCsv(string.Empty)).Append(',')
                .Append(CampoCsv(programa.Programa)).Append(',')
                .Append(programa.Activos.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(programa.Inactivos.ToString(CultureInfo.InvariantCulture)).AppendLine();
        }

        var contenido = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
            .ToArray();
        var nombre = $"cobertura-{DateTimeOffset.UtcNow:yyyyMMdd}.csv";
        return File(contenido, "text/csv; charset=utf-8", nombre);
    }

    private (bool EsDirigente, int? ComiteId) ResolverAlcance(int? filtroSolicitado)
    {
        if (!User.IsInRole(IdentityRoles.DirigenteComite))
        {
            return (false, filtroSolicitado);
        }

        var comite = User.FindFirst(IdentityClaimTypes.ComiteId)?.Value;
        var comiteId = int.TryParse(
            comite,
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out var parsedComiteId)
            ? parsedComiteId
            : (int?)null;
        return (true, comiteId);
    }

    private static string CampoCsv(string valor)
    {
        if (valor.Length > 0 && "=+-@\t\r".Contains(valor[0]))
        {
            valor = "'" + valor;
        }

        return $"\"{valor.Replace("\"", "\"\"")}\"";
    }
}
