using Proyecto.Modules.Staging.Entities;

namespace Proyecto.Modules.Staging.Models;

public sealed class ImportacionLoteViewModel
{
    public required LoteImportacion Lote { get; init; }
    public IReadOnlyList<FilaImportacionStaging> Filas { get; init; } = [];
    public EstadoFilaImportacion? Estado { get; init; }
    public int Pagina { get; init; }
    public int TotalPaginas { get; init; }
}
