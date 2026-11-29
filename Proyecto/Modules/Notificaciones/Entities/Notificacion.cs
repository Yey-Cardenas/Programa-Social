using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Revalidacion.Entities;

namespace Proyecto.Modules.Notificaciones.Entities;

public class Notificacion
{
    public int Id { get; set; }
    public int BeneficiarioId { get; set; }
    public Beneficiario Beneficiario { get; set; } = null!;
    public int RevalidacionId { get; set; }
    public RevalidacionBeneficiario Revalidacion { get; set; } = null!;
    public required string Mensaje { get; set; }
    public DateTimeOffset CreadaUtc { get; set; }
    public DateTimeOffset? FechaEnvioUtc { get; set; }
    public DateTimeOffset? UltimoIntentoUtc { get; set; }
    public int Intentos { get; set; }
    public EstadoNotificacion Estado { get; set; } = EstadoNotificacion.Pendiente;
    public int? BeneficiarioActivoId { get; set; }
}
