namespace Proyecto.Modules.InscripcionDigital.Entities;

public sealed class SesionCiudadana
{
    public int Id { get; set; }
    public Guid Token { get; set; }
    public required string Dni { get; set; }
    public required string OtpHash { get; set; }
    public DateTimeOffset OtpExpiracion { get; set; }
    public int IntentosFallidos { get; set; }
    public bool Verificada { get; set; }
    public bool Invalidada { get; set; }
    public string? IpOrigen { get; set; }
    public string? UserAgent { get; set; }
    public DateTimeOffset CreadaUtc { get; set; }
    public DateTimeOffset UltimaActividadUtc { get; set; }
}
