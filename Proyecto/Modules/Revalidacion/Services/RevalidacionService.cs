using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Proyecto.Data;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Beneficiarios.Interfaces;
using Proyecto.Modules.Notificaciones.Entities;
using Proyecto.Modules.Revalidacion.Entities;
using Proyecto.Modules.Revalidacion.Interfaces;

namespace Proyecto.Modules.Revalidacion.Services;

public sealed class RevalidacionService(
    AppDbContext context,
    IConfiguration configuration,
    IBeneficiarioService beneficiarioService) : IRevalidacionService
{
    private int Meses => ConfiguracionPositiva("Revalidacion:Meses", 6);
    private int DiasGracia => ConfiguracionPositiva("Revalidacion:DiasGracia", 30);

    public async Task<IReadOnlyList<RevalidacionBeneficiario>> ObtenerPendientesAsync(
        int? comiteId = null,
        CancellationToken cancellationToken = default)
    {
        await CalcularPendientesAsync(cancellationToken);
        return await context.Revalidaciones
            .AsNoTracking()
            .Include(revalidacion => revalidacion.Beneficiario)
                .ThenInclude(beneficiario => beneficiario.Comite)
            .Where(revalidacion => revalidacion.Estado == EstadoRevalidacion.Pendiente
                && revalidacion.Beneficiario.Activo
                && revalidacion.FechaProgramadaUtc <= DateTime.UtcNow
                && (comiteId == null || revalidacion.Beneficiario.ComiteId == comiteId))
            .OrderBy(revalidacion => revalidacion.FechaProgramadaUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Beneficiario>> ObtenerBeneficiariosActivosAsync(
        int? comiteId = null,
        CancellationToken cancellationToken = default) =>
        await context.Beneficiarios
            .AsNoTracking()
            .Include(beneficiario => beneficiario.Comite)
            .Where(beneficiario => beneficiario.Activo
                && (comiteId == null || beneficiario.ComiteId == comiteId))
            .OrderBy(beneficiario => beneficiario.Dni)
            .ToListAsync(cancellationToken);

    public async Task<bool> RevalidarAsync(
        int beneficiarioId,
        string usuarioId,
        int? comiteId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        await CalcularPendientesAsync(cancellationToken);
        var pendiente = await context.Revalidaciones
            .Include(item => item.Beneficiario)
            .SingleOrDefaultAsync(item => item.BeneficiarioId == beneficiarioId
                && item.Estado == EstadoRevalidacion.Pendiente
                && item.FechaProgramadaUtc <= DateTime.UtcNow
                && item.Beneficiario.Activo
                && (comiteId == null || item.Beneficiario.ComiteId == comiteId),
                cancellationToken);
        if (pendiente is null)
        {
            return false;
        }

        pendiente.Estado = EstadoRevalidacion.Completa;
        pendiente.FechaResultadoUtc = DateTime.UtcNow;
        pendiente.UsuarioId = usuarioId;
        var notificacionesActivas = await context.Notificaciones
            .Where(item => item.RevalidacionId == pendiente.Id
                && item.BeneficiarioActivoId != null)
            .ToListAsync(cancellationToken);
        foreach (var notificacion in notificacionesActivas)
        {
            if (notificacion.Estado == EstadoNotificacion.Pendiente)
            {
                context.Notificaciones.Remove(notificacion);
            }
            else
            {
                notificacion.BeneficiarioActivoId = null;
            }
        }
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> InactivarPorFaltaRevalidacionAsync(
        int beneficiarioId,
        string usuarioId,
        int? comiteId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        await CalcularPendientesAsync(cancellationToken);
        var pendiente = await context.Revalidaciones
            .AsNoTracking()
            .Include(item => item.Beneficiario)
            .SingleOrDefaultAsync(item => item.BeneficiarioId == beneficiarioId
                && item.Estado == EstadoRevalidacion.Pendiente
                && item.FechaProgramadaUtc <= DateTime.UtcNow
                && item.Beneficiario.Activo
                && (comiteId == null || item.Beneficiario.ComiteId == comiteId),
                cancellationToken);
        if (pendiente is null
            || DateTime.UtcNow < pendiente.FechaProgramadaUtc.AddDays(DiasGracia))
        {
            return false;
        }

        return await beneficiarioService.InactivarAsync(
            beneficiarioId,
            usuarioId,
            "Falta de revalidación",
            comiteId,
            cancellationToken);
    }

    public async Task<int> SimularVencimientoAsync(
        IReadOnlyCollection<int> beneficiarioIds,
        string usuarioId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        ArgumentNullException.ThrowIfNull(beneficiarioIds);
        var ids = beneficiarioIds.Distinct().ToArray();
        if (ids.Length > 20)
        {
            throw new ArgumentOutOfRangeException(
                nameof(beneficiarioIds),
                "Se pueden simular como máximo 20 beneficiarios por operación.");
        }
        if (ids.Length == 0)
        {
            return 0;
        }

        var beneficiarios = await context.Beneficiarios
            .Where(item => item.Activo && ids.Contains(item.Id))
            .ToListAsync(cancellationToken);
        if (beneficiarios.Count != ids.Length)
        {
            throw new ArgumentException(
                "Uno o más beneficiarios no existen o están inactivos.",
                nameof(beneficiarioIds));
        }

        var revalidaciones = await context.Revalidaciones
            .Where(item => ids.Contains(item.BeneficiarioId)
                && item.Estado == EstadoRevalidacion.Completa
                && item.FechaResultadoUtc != null)
            .OrderByDescending(item => item.FechaResultadoUtc)
            .ToListAsync(cancellationToken);
        var objetivo = DateTime.UtcNow.AddMonths(-Meses - 1);
        foreach (var beneficiario in beneficiarios)
        {
            var ultima = revalidaciones.FirstOrDefault(item =>
                item.BeneficiarioId == beneficiario.Id);
            if (ultima is null)
            {
                ultima = new RevalidacionBeneficiario
                {
                    BeneficiarioId = beneficiario.Id,
                    FechaProgramadaUtc = objetivo.AddMonths(Meses),
                    FechaResultadoUtc = objetivo,
                    UsuarioId = usuarioId,
                    Estado = EstadoRevalidacion.Completa
                };
                context.Revalidaciones.Add(ultima);
            }
            else
            {
                ultima.FechaResultadoUtc = objetivo;
                ultima.UsuarioId = usuarioId;
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        return beneficiarios.Count;
    }

    private async Task CalcularPendientesAsync(CancellationToken cancellationToken)
    {
        var ahora = DateTime.UtcNow;
        var beneficiarios = await context.Beneficiarios
            .AsNoTracking()
            .Where(item => item.Activo)
            .Select(item => new { item.Id, item.Dni, item.FechaAltaUtc })
            .ToListAsync(cancellationToken);
        if (beneficiarios.Count == 0)
        {
            return;
        }

        // Consultas globales (JOIN en BD) — evita listas IN de miles de parámetros
        var ultimasFechas = await context.Revalidaciones
            .AsNoTracking()
            .Where(item => item.Estado == EstadoRevalidacion.Completa
                && item.FechaResultadoUtc != null)
            .GroupBy(item => item.BeneficiarioId)
            .Select(grupo => new
            {
                BeneficiarioId = grupo.Key,
                Fecha = grupo.Max(item => item.FechaResultadoUtc)
            })
            .ToDictionaryAsync(item => item.BeneficiarioId, item => item.Fecha, cancellationToken);
        var pendientes = await context.Revalidaciones
            .AsNoTracking()
            .Where(item => item.Estado == EstadoRevalidacion.Pendiente)
            .Select(item => item.BeneficiarioId)
            .ToHashSetAsync(cancellationToken);

        foreach (var beneficiario in beneficiarios)
        {
            var fechaBase = ultimasFechas.TryGetValue(beneficiario.Id, out var fechaRevalidacion)
                ? fechaRevalidacion!.Value
                : beneficiario.FechaAltaUtc.UtcDateTime;
            var vencimiento = fechaBase.AddMonths(Meses);
            if (vencimiento <= ahora && pendientes.Add(beneficiario.Id))
            {
                context.Revalidaciones.Add(new RevalidacionBeneficiario
                {
                    BeneficiarioId = beneficiario.Id,
                    FechaProgramadaUtc = vencimiento,
                    Estado = EstadoRevalidacion.Pendiente
                });

                // Notificación ciudadana: habilita el trámite de revalidación digital
                var textos = Proyecto.Modules.InscripcionDigital.Services.NotificacionCiudadanoHelper
                    .Textos(
                        Proyecto.Modules.InscripcionDigital.Entities.TipoNotificacionCiudadano.RevalidacionPendiente,
                        Proyecto.Modules.InscripcionDigital.Entities.TipoSolicitudBitacora.Revalidacion);
                await Proyecto.Modules.InscripcionDigital.Services.NotificacionCiudadanoHelper
                    .RegistrarAsync(context, beneficiario.Dni,
                        Proyecto.Modules.InscripcionDigital.Entities.TipoNotificacionCiudadano.RevalidacionPendiente,
                        textos.Titulo, textos.Mensaje,
                        Proyecto.Modules.InscripcionDigital.Entities.TipoSolicitudBitacora.Revalidacion,
                        numeroSeguimiento: null, cancellationToken);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private int ConfiguracionPositiva(string clave, int valorPredeterminado)
    {
        var valor = configuration.GetValue(clave, valorPredeterminado);
        return valor > 0
            ? valor
            : throw new InvalidOperationException($"La configuración '{clave}' debe ser mayor que cero.");
    }
}
