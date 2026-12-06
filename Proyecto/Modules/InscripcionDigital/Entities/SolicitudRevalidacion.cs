using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Beneficiarios.Entities;

namespace Proyecto.Modules.InscripcionDigital.Entities;

public sealed class SolicitudRevalidacion
{
    public int Id { get; set; }
    public int BeneficiarioId { get; set; }
    public Beneficiario Beneficiario { get; set; } = null!;
    public required string Dni { get; set; }
    public string? Telefono { get; set; }
    public string? DatosActualizados { get; set; }
    public required string NumeroSeguimiento { get; set; }
    public EstadoSolicitud Estado { get; set; } = EstadoSolicitud.Presentada;
    public bool OtpVerificado { get; set; }
    public DateTimeOffset FechaPresentacion { get; set; }
    public DateTimeOffset FechaUltimaActividad { get; set; }
    public DateTimeOffset? FechaResolucion { get; set; }
    public string? UsuarioRevisionId { get; set; }
    public ApplicationUser? UsuarioRevision { get; set; }
    public string? MotivoObservacion { get; set; }
    public string? MotivoRechazo { get; set; }
    /// <summary>
    /// Almacena el token de la sesión ciudadana al momento de presentar la solicitud.
    /// NOTA: este campo ya no se usa para autorización — la subsanación se
    /// autoriza por DNI de sesión activa (ver IniciarSubsanacionAsync).
    /// Se mantiene para trazabilidad histórica y se eliminará en una migración futura.
    /// </summary>
    public Guid? SesionCiudadanaToken { get; set; }
    public ICollection<DocumentoAdjunto> Documentos { get; set; } = [];
}
