using Proyecto.Modules.Staging.Entities;

namespace Proyecto.Modules.Staging.Models;

public sealed class ImportacionIndexViewModel
{
    public IReadOnlyList<LoteImportacion> Lotes { get; set; } = [];
}
