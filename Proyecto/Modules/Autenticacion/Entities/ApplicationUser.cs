using Microsoft.AspNetCore.Identity;
using Proyecto.Modules.Beneficiarios.Entities;

namespace Proyecto.Modules.Autenticacion.Entities;

public class ApplicationUser : IdentityUser
{
    public int? ComiteId { get; set; }
    public Comite? Comite { get; set; }
    public bool Activo { get; set; } = true;
    public bool DebeCambiarContrasena { get; set; }
    public string? CreadoPorUsuarioId { get; set; }
    public DateTimeOffset? CreadoUtc { get; set; }
    public string? ActualizadoPorUsuarioId { get; set; }
    public DateTimeOffset? ActualizadoUtc { get; set; }
}
