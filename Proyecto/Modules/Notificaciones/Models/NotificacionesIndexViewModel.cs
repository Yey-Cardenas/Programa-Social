using Proyecto.Modules.Notificaciones.Entities;

namespace Proyecto.Modules.Notificaciones.Models;

public sealed class NotificacionesIndexViewModel
{
    public required IReadOnlyList<Notificacion> Notificaciones { get; init; }
}
