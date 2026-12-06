using Proyecto.Modules.InscripcionDigital.Entities;

namespace Proyecto.Modules.InscripcionDigital.Interfaces;

public interface INotificacionCiudadanoService
{
    /// <summary>Lista las notificaciones del ciudadano, no leídas primero.</summary>
    Task<IReadOnlyList<NotificacionCiudadano>> ListarPorDniAsync(
        string dni, CancellationToken ct = default);

    /// <summary>Cantidad de notificaciones sin leer (para el indicador).</summary>
    Task<int> ContarNoLeidasAsync(string dni, CancellationToken ct = default);

    /// <summary>Marca una notificación como leída verificando que pertenezca al DNI.</summary>
    Task<bool> MarcarLeidaAsync(int id, string dni, CancellationToken ct = default);

    /// <summary>Marca todas las notificaciones del ciudadano como leídas.</summary>
    Task<int> MarcarTodasLeidasAsync(string dni, CancellationToken ct = default);

    /// <summary>Últimas N notificaciones para el panel principal.</summary>
    Task<IReadOnlyList<NotificacionCiudadano>> UltimasAsync(
        string dni, int cantidad = 5, CancellationToken ct = default);
}
