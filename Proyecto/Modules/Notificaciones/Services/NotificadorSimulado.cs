using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Proyecto.Modules.Notificaciones.Entities;
using Proyecto.Modules.Notificaciones.Interfaces;

namespace Proyecto.Modules.Notificaciones.Services;

public sealed class NotificadorSimulado(
    IConfiguration configuration,
    ILogger<NotificadorSimulado> logger) : INotificador
{
    public Task<bool> EnviarAsync(
        Notificacion notificacion,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var simularFallo = configuration.GetValue("Notificaciones:SimularFallo", false);
        logger.LogInformation(
            "Envío simulado de notificación {NotificacionId} para beneficiario {BeneficiarioId}. Fallo simulado: {SimularFallo}",
            notificacion.Id,
            notificacion.BeneficiarioId,
            simularFallo);
        return Task.FromResult(!simularFallo);
    }
}
