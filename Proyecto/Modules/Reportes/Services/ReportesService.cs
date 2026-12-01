using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Proyecto.Data;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Reportes.Interfaces;
using Proyecto.Modules.Reportes.Models;

namespace Proyecto.Modules.Reportes.Services;

public sealed class ReportesService(
    AppDbContext context,
    IMemoryCache? memoryCache = null,
    ReportCacheVersion? cacheVersion = null) : IReportesService
{
    public Task<int> ContarBeneficiariosActivosAsync(
        CancellationToken cancellationToken = default) =>
        context.Beneficiarios.AsNoTracking()
            .CountAsync(beneficiario => beneficiario.Activo, cancellationToken);

    public async Task<CoberturaReporte> ObtenerCoberturaAsync(
        int? comiteId,
        CancellationToken cancellationToken = default)
    {
        if (memoryCache is not null && cacheVersion is not null)
        {
            var alcance = comiteId?.ToString(
                System.Globalization.CultureInfo.InvariantCulture) ?? "todos";
            var key = $"reportes:cobertura:{cacheVersion.Current}:{alcance}";
            var cobertura = await memoryCache.GetOrCreateAsync(key, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
                return await CalcularCoberturaAsync(comiteId, cancellationToken);
            });
            return cobertura ?? throw new InvalidOperationException(
                "No se pudo calcular el reporte de cobertura.");
        }

        return await CalcularCoberturaAsync(comiteId, cancellationToken);
    }

    private async Task<CoberturaReporte> CalcularCoberturaAsync(
        int? comiteId,
        CancellationToken cancellationToken)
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
        var comites = await ObtenerComitesAsync(comiteId, cancellationToken);
        var programas = await ObtenerProgramasAsync(cancellationToken);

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

    private async Task<IReadOnlyList<CatalogoComite>> ObtenerComitesAsync(
        int? comiteId,
        CancellationToken cancellationToken)
    {
        if (memoryCache is null || cacheVersion is null)
        {
            return await ConsultarComitesAsync(comiteId, cancellationToken);
        }

        var key = $"catalogos:comites:{cacheVersion.Current}:{comiteId?.ToString() ?? "todos"}";
        var comites = await memoryCache.GetOrCreateAsync(key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            return await ConsultarComitesAsync(comiteId, cancellationToken);
        });
        return comites ?? throw new InvalidOperationException("No se pudo cargar el catálogo de comités.");
    }

    private Task<List<CatalogoComite>> ConsultarComitesAsync(
        int? comiteId,
        CancellationToken cancellationToken) =>
        context.Comites.AsNoTracking()
            .Where(comite => !comiteId.HasValue || comite.Id == comiteId.Value)
            .OrderBy(comite => comite.Nombre)
            .Select(comite => new CatalogoComite(comite.Id, comite.Nombre))
            .ToListAsync(cancellationToken);

    private async Task<IReadOnlyList<CatalogoPrograma>> ObtenerProgramasAsync(
        CancellationToken cancellationToken)
    {
        if (memoryCache is null || cacheVersion is null)
        {
            return await ConsultarProgramasAsync(cancellationToken);
        }

        var key = $"catalogos:programas:{cacheVersion.Current}";
        var programas = await memoryCache.GetOrCreateAsync(key, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            return await ConsultarProgramasAsync(cancellationToken);
        });
        return programas ?? throw new InvalidOperationException("No se pudo cargar el catálogo de programas.");
    }

    private Task<List<CatalogoPrograma>> ConsultarProgramasAsync(
        CancellationToken cancellationToken) =>
        context.Programas.AsNoTracking()
            .OrderBy(programa => programa.Nombre)
            .Select(programa => new CatalogoPrograma(programa.Id, programa.Nombre))
            .ToListAsync(cancellationToken);

    private sealed record CatalogoComite(int Id, string Nombre);
    private sealed record CatalogoPrograma(int Id, string Nombre);
}
