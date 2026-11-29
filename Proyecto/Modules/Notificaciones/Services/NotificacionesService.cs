using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Proyecto.Data;
using Proyecto.Modules.Revalidacion.Entities;
using Proyecto.Modules.Notificaciones.Entities;
using Proyecto.Modules.Notificaciones.Interfaces;
using Proyecto.Modules.Revalidacion.Interfaces;

namespace Proyecto.Modules.Notificaciones.Services;

public sealed class NotificacionesService(
    AppDbContext context,
    IRevalidacionService revalidacionService,
    INotificador notificador,
    ILogger<NotificacionesService> logger) : INotificacionesService
{
    private const int MaxNotificacionesPorCiclo = 200;
    private const int MaxReintentos = 3;

    public async Task<int> ProcesarCicloAsync(CancellationToken cancellationToken = default)
    {
        var pendientesRevalidacion =
            await revalidacionService.ObtenerPendientesAsync(cancellationToken: cancellationToken);
        var activos = await context.Notificaciones
            .Where(item => item.BeneficiarioActivoId != null
                && item.Revalidacion.Estado == EstadoRevalidacion.Pendiente
                && item.Beneficiario.Activo)
            .Select(item => item.BeneficiarioId)
            .ToHashSetAsync(cancellationToken);
        var idsRevalidaciones = pendientesRevalidacion
            .Select(revalidacion => revalidacion.Id)
            .ToArray();
        var revalidacionesNotificadas = idsRevalidaciones.Length == 0
            ? new HashSet<int>()
            : await context.Notificaciones
                .Where(item => idsRevalidaciones.Contains(item.RevalidacionId))
                .Select(item => item.RevalidacionId)
                .ToHashSetAsync(cancellationToken);

        var nuevas = pendientesRevalidacion
            .Where(item => !revalidacionesNotificadas.Contains(item.Id)
                && activos.Add(item.BeneficiarioId))
            .Take(MaxNotificacionesPorCiclo)
            .Select(item => new Notificacion
            {
                BeneficiarioId = item.BeneficiarioId,
                BeneficiarioActivoId = item.BeneficiarioId,
                RevalidacionId = item.Id,
                Mensaje = $"Se requiere revalidar al beneficiario {item.Beneficiario.Dni}.",
                CreadaUtc = DateTimeOffset.UtcNow,
                Estado = EstadoNotificacion.Pendiente
            })
            .ToList();
        if (nuevas.Count > 0)
        {
            context.Notificaciones.AddRange(nuevas);
            await context.SaveChangesAsync(cancellationToken);
        }

        var cola = await context.Notificaciones
            .Where(item => item.Estado == EstadoNotificacion.Pendiente
                && item.BeneficiarioActivoId != null
                && item.Revalidacion.Estado == EstadoRevalidacion.Pendiente
                && item.Beneficiario.Activo)
            .OrderBy(item => item.CreadaUtc)
            .Take(MaxNotificacionesPorCiclo)
            .ToListAsync(cancellationToken);
        foreach (var notificacion in cola)
        {
            await ProcesarEnvioAsync(notificacion, cancellationToken);
        }

        return nuevas.Count;
    }

    public async Task<IReadOnlyList<Notificacion>> ListarAsync(
        int? comiteId,
        CancellationToken cancellationToken = default) =>
        await context.Notificaciones
            .AsNoTracking()
            .Include(item => item.Beneficiario)
                .ThenInclude(beneficiario => beneficiario.Comite)
            .Where(item => comiteId == null || item.Beneficiario.ComiteId == comiteId)
            .OrderByDescending(item => item.CreadaUtc)
            .ToListAsync(cancellationToken);

    public async Task<bool> ReintentarAsync(
        int id,
        int? comiteId,
        CancellationToken cancellationToken = default)
    {
        var notificacion = await context.Notificaciones
            .Include(item => item.Beneficiario)
            .Include(item => item.Revalidacion)
            .SingleOrDefaultAsync(item => item.Id == id
                && (comiteId == null || item.Beneficiario.ComiteId == comiteId),
                cancellationToken);
        if (notificacion is null
            || notificacion.Estado != EstadoNotificacion.Fallida
            || notificacion.BeneficiarioActivoId is null
            || notificacion.Revalidacion.Estado != EstadoRevalidacion.Pendiente
            || notificacion.Intentos > MaxReintentos)
        {
            return false;
        }

        notificacion.Estado = EstadoNotificacion.Pendiente;
        await context.SaveChangesAsync(cancellationToken);
        await ProcesarEnvioAsync(notificacion, cancellationToken);
        return true;
    }

    private async Task ProcesarEnvioAsync(
        Notificacion notificacion,
        CancellationToken cancellationToken)
    {
        notificacion.Intentos++;
        notificacion.UltimoIntentoUtc = DateTimeOffset.UtcNow;
        try
        {
            var enviada = await notificador.EnviarAsync(notificacion, cancellationToken);
            notificacion.Estado = enviada
                ? EstadoNotificacion.Enviada
                : EstadoNotificacion.Fallida;
            if (enviada)
            {
                notificacion.FechaEnvioUtc = DateTimeOffset.UtcNow;
                notificacion.BeneficiarioActivoId = null;
            }
            else if (notificacion.Intentos > MaxReintentos)
            {
                notificacion.BeneficiarioActivoId = null;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            notificacion.Estado = EstadoNotificacion.Fallida;
            if (notificacion.Intentos > MaxReintentos)
            {
                notificacion.BeneficiarioActivoId = null;
            }
            logger.LogError(
                exception,
                "Falló el envío simulado de la notificación {NotificacionId}.",
                notificacion.Id);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
