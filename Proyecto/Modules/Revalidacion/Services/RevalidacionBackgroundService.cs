using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Proyecto.Modules.Notificaciones.Interfaces;

namespace Proyecto.Modules.Revalidacion.Services;

public sealed class RevalidacionBackgroundService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<RevalidacionBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var minutos = configuration.GetValue("Notificaciones:IntervaloMinutos", 60);
        if (minutos <= 0)
        {
            throw new InvalidOperationException(
                "La configuración 'Notificaciones:IntervaloMinutos' debe ser mayor que cero.");
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(minutos));
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<INotificacionesService>();
                var creadas = await service.ProcesarCicloAsync(stoppingToken);
                logger.LogInformation(
                    "Ciclo de revalidación y notificaciones completado. Notificaciones creadas: {Creadas}.",
                    creadas);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Falló el ciclo de revalidación y notificaciones.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
