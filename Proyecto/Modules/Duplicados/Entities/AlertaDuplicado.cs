using Proyecto.Modules.Beneficiarios.Entities;

namespace Proyecto.Modules.Duplicados.Entities;

public sealed class AlertaDuplicado
{
    public int Id { get; set; }
    public int BeneficiarioId { get; set; }
    public Beneficiario BeneficiarioExistente { get; set; } = null!;
    public int ComiteSolicitadoId { get; set; }
    public Comite ComiteSolicitado { get; set; } = null!;
    public string Dni { get; set; } = string.Empty;
    public string NombresSolicitados { get; set; } = string.Empty;
    public string ApellidosSolicitados { get; set; } = string.Empty;
    public string? DireccionSolicitada { get; set; }
    public string UsuarioReportaId { get; set; } = string.Empty;
    public DateTimeOffset CreadaUtc { get; set; }
    public EstadoAlertaDuplicado Estado { get; set; } = EstadoAlertaDuplicado.Pendiente;
    public string? ResueltaPorUsuarioId { get; set; }
    public DateTimeOffset? ResueltaUtc { get; set; }
}

public enum EstadoAlertaDuplicado
{
    Pendiente,
    DuplicadoConfirmado,
    FalsoPositivo
}
