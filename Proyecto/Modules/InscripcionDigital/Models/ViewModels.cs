using System.ComponentModel.DataAnnotations;

namespace Proyecto.Modules.InscripcionDigital.Models;

public sealed class NuevaInscripcionViewModel
{
    public string Dni { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese sus nombres.")]
    [MaxLength(150)]
    public string Nombres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese sus apellidos.")]
    [MaxLength(150)]
    public string Apellidos { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? FechaNacimiento { get; set; }

    [MaxLength(20)]
    public string? Telefono { get; set; }

    [MaxLength(500)]
    public string? Direccion { get; set; }

    public int? ComiteId { get; set; }
    public int? ProgramaId { get; set; }
}

public sealed class RevalidacionDigitalViewModel
{
    public string Dni { get; set; } = string.Empty;
    public string NombresBeneficiario { get; set; } = string.Empty;
    public string ComiteNombre { get; set; } = string.Empty;
    public int BeneficiarioId { get; set; }

    [MaxLength(20)]
    public string? Telefono { get; set; }

    [MaxLength(4000)]
    public string? DatosActualizados { get; set; }
}

public sealed class SeguimientoViewModel
{
    public string NumeroSeguimiento { get; set; } = string.Empty;
    public string TipoTramite { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTimeOffset FechaPresentacion { get; set; }
    public DateTimeOffset? FechaResolucion { get; set; }
    public string? MotivoObservacion { get; set; }
    public string? MotivoRechazo { get; set; }
}

public sealed class RevisionSolicitudViewModel
{
    public int Id { get; set; }
    public string TipoTramite { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public string NombreSolicitante { get; set; } = string.Empty;
    public string NumeroSeguimiento { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTimeOffset FechaPresentacion { get; set; }
    public string? ComiteNombre { get; set; }
    public bool OtpVerificado { get; set; }

    // Para el formulario de observación/rechazo
    [MaxLength(1000)]
    public string? Motivo { get; set; }
}

public sealed class BandejaSolicitudesViewModel
{
    public string FiltroTipo { get; init; } = "todas";
    public string FiltroEstado { get; init; } = string.Empty;
    public string FiltroDni { get; init; } = string.Empty;
    public IReadOnlyList<RevisionSolicitudViewModel> Inscripciones { get; init; } = [];
    public IReadOnlyList<RevisionSolicitudViewModel> Revalidaciones { get; init; } = [];
}
