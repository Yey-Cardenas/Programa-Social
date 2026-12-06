namespace Proyecto.Modules.InscripcionDigital.Models;

public sealed class MisSolicitudesViewModel
{
    public IReadOnlyList<ResumenSolicitudViewModel> Inscripciones { get; init; } = [];
    public IReadOnlyList<ResumenSolicitudViewModel> Revalidaciones { get; init; } = [];
}

public sealed class ResumenSolicitudViewModel
{
    public int Id { get; init; }
    public string Tipo { get; init; } = string.Empty;
    public string NumeroSeguimiento { get; init; } = string.Empty;
    public string Estado { get; init; } = string.Empty;
    public DateTimeOffset FechaPresentacion { get; init; }
    public string? MotivoObservacion { get; init; }
    public string? MotivoRechazo { get; init; }

    public bool EsSubsanable => Estado == "Observada";
    public bool EstaObservada => Estado == "Observada";
}

public sealed class SubsanacionViewModel
{
    public int Id { get; init; }
    public string Tipo { get; init; } = string.Empty;
    public string NumeroSeguimiento { get; init; } = string.Empty;
    public string? MotivoObservacion { get; init; }
    public IReadOnlyList<DocumentoResumenViewModel> Documentos { get; init; } = [];
}

public sealed class DocumentoResumenViewModel
{
    public int Id { get; init; }
    public string NombreOriginal { get; init; } = string.Empty;
    public string Estado { get; init; } = string.Empty;
    public bool Rechazado { get; init; }
}
