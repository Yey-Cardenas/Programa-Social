namespace Proyecto.Modules.Staging.Entities;

public sealed class FilaImportacionStaging
{
    public int Id { get; set; }
    public int LoteImportacionId { get; set; }
    public LoteImportacion LoteImportacion { get; set; } = null!;
    public int NumeroFila { get; set; }
    public required string Dni { get; set; }
    public required string Nombres { get; set; }
    public required string Apellidos { get; set; }
    public required string Direccion { get; set; }
    public required string Comite { get; set; }
    public int? ComiteId { get; set; }
    public EstadoFilaImportacion Estado { get; set; }
    public string? MotivoError { get; set; }
}
