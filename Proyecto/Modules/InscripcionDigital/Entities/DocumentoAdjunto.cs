namespace Proyecto.Modules.InscripcionDigital.Entities;

public sealed class DocumentoAdjunto
{
    public int Id { get; set; }
    public int? SolicitudInscripcionId { get; set; }
    public SolicitudInscripcion? SolicitudInscripcion { get; set; }
    public int? SolicitudRevalidacionId { get; set; }
    public SolicitudRevalidacion? SolicitudRevalidacion { get; set; }
    public required string TipoDocumento { get; set; }
    public required string NombreOriginal { get; set; }
    public required string NombreEnDisco { get; set; }
    public required string RutaRelativa { get; set; }
    public required string TipoContenido { get; set; }
    public long TamanioBytes { get; set; }
    public EstadoDocumento Estado { get; set; } = EstadoDocumento.Cargado;
    public int? DocumentoReemplazadoId { get; set; }
    public DocumentoAdjunto? DocumentoReemplazado { get; set; }
    public DateTimeOffset CargadoUtc { get; set; }
    public string? IpCarga { get; set; }
}
