using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Models;

namespace Proyecto.Modules.InscripcionDigital.Interfaces;

public interface ISolicitudInscripcionService
{
    Task<ResultadoPresentacion> PresentarAsync(PresentarInscripcionDto dto, CancellationToken ct = default);
    Task<SolicitudInscripcion?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<SolicitudInscripcion?> ObtenerPorSeguimientoAsync(string numeroSeguimiento, CancellationToken ct = default);
    Task<IReadOnlyList<SolicitudInscripcion>> ListarActivasAsync(int? comiteId, EstadoSolicitud? estado = null, string? dni = null, CancellationToken ct = default);
    Task<IReadOnlyList<SolicitudInscripcion>> ListarPorDniAsync(string dni, CancellationToken ct = default);
    Task<ResultadoAccion> AprobarAsync(int id, string usuarioId, string? ip, CancellationToken ct = default);
    Task<ResultadoAccion> ObservarAsync(int id, string motivo, string usuarioId, string? ip, CancellationToken ct = default);
    Task<ResultadoAccion> RechazarAsync(int id, string motivo, string usuarioId, string? ip, CancellationToken ct = default);
    Task<ResultadoAccion> IniciarSubsanacionAsync(int id, string dni, string? ip, CancellationToken ct = default);
    Task<ResultadoAccion> CompletarSubsanacionAsync(int id, string dni, string? ip, CancellationToken ct = default);
}
