using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Reportes.Interfaces;
using Proyecto.Modules.Reportes.Models;

namespace Proyecto.Modules.Reportes.Services;

public sealed class ReportesService(AppDbContext context) : IReportesService
{
    public Task<int> ContarBeneficiariosActivosAsync(
        CancellationToken cancellationToken = default) =>
        context.Beneficiarios.AsNoTracking()
            .CountAsync(beneficiario => beneficiario.Activo, cancellationToken);

    public async Task<CoberturaReporte> ObtenerCoberturaAsync(
        int? comiteId,
        CancellationToken cancellationToken = default)
    {
        var beneficiarios = context.Beneficiarios.AsNoTracking().AsQueryable();
        if (comiteId.HasValue)
        {
            beneficiarios = beneficiarios.Where(beneficiario => beneficiario.ComiteId == comiteId.Value);
        }

        var conteosPorComite = await beneficiarios
            .GroupBy(beneficiario => beneficiario.ComiteId)
            .Select(grupo => new
            {
                ComiteId = grupo.Key,
                Activos = grupo.Count(beneficiario => beneficiario.Activo),
                Inactivos = grupo.Count(beneficiario => !beneficiario.Activo)
            })
            .ToDictionaryAsync(conteo => conteo.ComiteId, cancellationToken);
        var comites = await context.Comites.AsNoTracking()
            .Where(comite => !comiteId.HasValue || comite.Id == comiteId.Value)
            .OrderBy(comite => comite.Nombre)
            .Select(comite => new { comite.Id, comite.Nombre })
            .ToListAsync(cancellationToken);

        var conteosPorPrograma = await beneficiarios
            .SelectMany(beneficiario => beneficiario.Programas.Select(programa => new
            {
                programa.Id,
                programa.Nombre,
                beneficiario.Activo
            }))
            .GroupBy(item => new { item.Id, item.Nombre })
            .Select(grupo => new
            {
                grupo.Key.Id,
                grupo.Key.Nombre,
                Activos = grupo.Count(item => item.Activo),
                Inactivos = grupo.Count(item => !item.Activo)
            })
            .ToDictionaryAsync(conteo => conteo.Id, cancellationToken);
        var programas = await context.Programas.AsNoTracking()
            .OrderBy(programa => programa.Nombre)
            .Select(programa => new { programa.Id, programa.Nombre })
            .ToListAsync(cancellationToken);

        return new CoberturaReporte(
            comites.Select(comite =>
            {
                conteosPorComite.TryGetValue(comite.Id, out var conteo);
                return new CoberturaComite(
                    comite.Id,
                    comite.Nombre,
                    conteo?.Activos ?? 0,
                    conteo?.Inactivos ?? 0);
            }).ToArray(),
            programas.Select(programa =>
            {
                conteosPorPrograma.TryGetValue(programa.Id, out var conteo);
                return new CoberturaPrograma(
                    programa.Id,
                    programa.Nombre,
                    conteo?.Activos ?? 0,
                    conteo?.Inactivos ?? 0);
            }).ToArray());
    }
}
