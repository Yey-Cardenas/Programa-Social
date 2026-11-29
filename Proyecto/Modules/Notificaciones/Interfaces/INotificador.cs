using Proyecto.Modules.Notificaciones.Entities;

namespace Proyecto.Modules.Notificaciones.Interfaces;

public interface INotificador
{
    Task<bool> EnviarAsync(Notificacion notificacion, CancellationToken cancellationToken = default);
}
