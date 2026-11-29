using Proyecto.Modules.Notificaciones.Entities;

namespace Proyecto.Modules.Notificaciones.Interfaces;

public interface INotificacionesService
{
    Task<int> ProcesarCicloAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Notificacion>> ListarAsync(
        int? comiteId,
        CancellationToken cancellationToken = default);
    Task<bool> ReintentarAsync(
        int id,
        int? comiteId,
        CancellationToken cancellationToken = default);
}
