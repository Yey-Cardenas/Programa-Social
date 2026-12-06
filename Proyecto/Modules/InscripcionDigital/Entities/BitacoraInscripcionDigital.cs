namespace Proyecto.Modules.InscripcionDigital.Entities;

public sealed class BitacoraInscripcionDigital
{
    public int Id { get; set; }
    public TipoSolicitudBitacora TipoSolicitud { get; set; }
    public int SolicitudId { get; set; }
    public EstadoSolicitud? EstadoAnterior { get; set; }
    public EstadoSolicitud EstadoNuevo { get; set; }
    public required string Actor { get; set; }
    public TipoActorBitacora TipoActor { get; set; }
    public DateTimeOffset FechaUtc { get; set; }
    public string? IpOrigen { get; set; }
    public string? Notas { get; set; }
}

public enum TipoSolicitudBitacora
{
    Inscripcion   = 0,
    Revalidacion  = 1
}

public enum TipoActorBitacora
{
    Ciudadano         = 0,
    PersonalMunicipal = 1,
    Sistema           = 2
}
