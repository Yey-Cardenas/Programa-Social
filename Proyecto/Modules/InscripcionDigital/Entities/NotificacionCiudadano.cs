namespace Proyecto.Modules.InscripcionDigital.Entities;

/// <summary>
/// Notificación dirigida a un ciudadano (identificado por DNI) sobre sus trámites.
/// El destinatario se almacena por DNI: la sesión ciudadana es por DNI,
/// no existe cuenta Identity para ciudadanos.
/// </summary>
public sealed class NotificacionCiudadano
{
    public int Id { get; set; }
    public required string Dni { get; set; }
    public required string Titulo { get; set; }
    public required string Mensaje { get; set; }
    public TipoNotificacionCiudadano Tipo { get; set; }
    /// <summary>Tipo de trámite relacionado, para el enlace directo.</summary>
    public TipoSolicitudBitacora? SolicitudTipo { get; set; }
    /// <summary>Número de seguimiento del trámite relacionado, si aplica.</summary>
    public string? NumeroSeguimiento { get; set; }
    public bool Leida { get; set; }
    public DateTimeOffset FechaCreacionUtc { get; set; }
    public DateTimeOffset? FechaLecturaUtc { get; set; }
}

public enum TipoNotificacionCiudadano
{
    SolicitudPresentada  = 0,
    SolicitudObservada   = 1,
    SolicitudAprobada    = 2,
    SolicitudRechazada   = 3,
    SubsanacionRecibida  = 4,
    RevalidacionPendiente = 5,
    RevalidacionAprobada  = 6,
    Informacion          = 9
}
