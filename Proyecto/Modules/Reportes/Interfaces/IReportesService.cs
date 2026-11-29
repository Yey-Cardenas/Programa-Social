using Proyecto.Modules.Reportes.Models;

namespace Proyecto.Modules.Reportes.Interfaces;

public interface IReportesService
{
    Task<int> ContarBeneficiariosActivosAsync(CancellationToken cancellationToken = default);

    Task<CoberturaReporte> ObtenerCoberturaAsync(
        int? comiteId,
        CancellationToken cancellationToken = default);
}
