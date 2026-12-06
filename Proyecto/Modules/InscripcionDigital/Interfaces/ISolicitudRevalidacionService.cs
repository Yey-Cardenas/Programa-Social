using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Models;

namespace Proyecto.Modules.InscripcionDigital.Interfaces;

public interface ISolicitudRevalidacionService
{
    Task<ResultadoPresentacion> PresentarAsync(PresentarRevalidacionDto dto, CancellationToken ct = default);
    Task<SolicitudRevalidacion?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<SolicitudRevalidacion?> ObtenerPorSeguimientoAsync(string numeroSeguimiento, CancellationToken ct = default);
    Task<IReadOnlyList<SolicitudRevalidacion>> ListarActivasAsync(int? comiteId, EstadoSolicitud? estado = null, string? dni = null, CancellationToken ct = default);
    Task<IReadOnlyList<SolicitudRevalidacion>> ListarPorDniAsync(string dni, CancellationToken ct = default);
    Task<ResultadoAccion> AprobarAsync(int id, string usuarioId, string? ip, CancellationToken ct = default);
    Task<ResultadoAccion> ObservarAsync(int id, string motivo, string usuarioId, string? ip, CancellationToken ct = default);
    Task<ResultadoAccion> RechazarAsync(int id, string motivo, string usuarioId, string? ip, CancellationToken ct = default);
    Task<ResultadoAccion> IniciarSubsanacionAsync(int id, string dni, string? ip, CancellationToken ct = default);
    Task<ResultadoAccion> CompletarSubsanacionAsync(int id, string dni, string? ip, CancellationToken ct = default);
}
