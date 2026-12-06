using Proyecto.Modules.InscripcionDigital.Entities;

namespace Proyecto.Modules.InscripcionDigital.Interfaces;

public interface IDocumentoService
{
    Task<DocumentoAdjunto> GuardarAsync(
        Stream contenido,
        string nombreOriginal,
        long tamanioBytes,
        string tipoDocumento,
        int? solicitudInscripcionId,
        int? solicitudRevalidacionId,
        string? ip,
        CancellationToken ct = default);

    Task<DocumentoAdjunto> ReemplazarAsync(
        Stream contenido,
        string nombreOriginal,
        long tamanioBytes,
        string tipoDocumento,
        int documentoAReemplazarId,
        string? ip,
        CancellationToken ct = default);

    Task<bool> CambiarEstadoAsync(int documentoId, EstadoDocumento estado, string usuarioId, CancellationToken ct = default);

    Task<(Stream Contenido, string TipoContenido, string NombreOriginal)?> ObtenerAsync(
        int documentoId,
        CancellationToken ct = default);

    Task EliminarAsync(int documentoId, CancellationToken ct = default);
}
