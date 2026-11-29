using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Revalidacion.Entities;

namespace Proyecto.Modules.Revalidacion.Interfaces;

public interface IRevalidacionService
{
    Task<IReadOnlyList<RevalidacionBeneficiario>> ObtenerPendientesAsync(
        int? comiteId = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Beneficiario>> ObtenerBeneficiariosActivosAsync(
        int? comiteId = null,
        CancellationToken cancellationToken = default);
    Task<bool> RevalidarAsync(
        int beneficiarioId,
        string usuarioId,
        int? comiteId,
        CancellationToken cancellationToken = default);
    Task<bool> InactivarPorFaltaRevalidacionAsync(
        int beneficiarioId,
        string usuarioId,
        int? comiteId,
        CancellationToken cancellationToken = default);
    Task<int> SimularVencimientoAsync(
        IReadOnlyCollection<int> beneficiarioIds,
        string usuarioId,
        CancellationToken cancellationToken = default);
}
