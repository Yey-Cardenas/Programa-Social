using Proyecto.Modules.Staging.Entities;
using Proyecto.Modules.Staging.Models;

namespace Proyecto.Modules.Staging.Interfaces;

public interface IStagingService
{
    IReadOnlyList<string> ValidarRegistro(RegistroStaging registro);

    Task<LoteImportacion> CargarAsync(
        Stream archivo,
        string nombreArchivo,
        long longitud,
        string usuarioId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LoteImportacion>> ListarLotesAsync(
        CancellationToken cancellationToken = default);

    Task<ImportacionLoteViewModel?> ObtenerRevisionAsync(
        int loteId,
        EstadoFilaImportacion? estado,
        int pagina,
        CancellationToken cancellationToken = default);

    Task<ResultadoAprobacionImportacion> AprobarAsync(
        int loteId,
        string usuarioId,
        CancellationToken cancellationToken = default);

    Task<bool> DescartarAsync(
        int loteId,
        string usuarioId,
        CancellationToken cancellationToken = default);
}
