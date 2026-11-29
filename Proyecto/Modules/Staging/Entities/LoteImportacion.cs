namespace Proyecto.Modules.Staging.Entities;

public sealed class LoteImportacion
{
    public int Id { get; set; }
    public required string UsuarioCargaId { get; set; }
    public DateTimeOffset FechaCargaUtc { get; set; }
    public EstadoLoteImportacion Estado { get; set; }
    public string? UsuarioAprobacionId { get; set; }
    public DateTimeOffset? FechaAprobacionUtc { get; set; }
    public string? UsuarioDescarteId { get; set; }
    public DateTimeOffset? FechaDescarteUtc { get; set; }
    public int TotalFilas { get; set; }
    public int FilasValidas { get; set; }
    public int FilasConError { get; set; }
    public ICollection<FilaImportacionStaging> Filas { get; set; } = [];
}
