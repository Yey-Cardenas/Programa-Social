using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Beneficiarios.Models;

namespace Proyecto.Modules.Beneficiarios.Interfaces;

public interface IBeneficiarioService
{
    Task<(IReadOnlyList<BeneficiarioDto> Beneficiarios, int Total)> ListarApiAsync(
        int? comiteId,
        int pagina,
        int tamano,
        CancellationToken cancellationToken = default);
    Task<BeneficiarioDto?> ObtenerApiAsync(
        int id,
        int? comiteId,
        CancellationToken cancellationToken = default);
    Task<BeneficiarioDto?> ObtenerApiPorDniAsync(
        string dni,
        int? comiteId,
        CancellationToken cancellationToken = default);
    Task<List<Beneficiario>> ListarAsync(
        int? comiteId,
        CancellationToken cancellationToken = default);
    Task<Beneficiario?> ObtenerAsync(
        int id,
        int? comiteId,
        CancellationToken cancellationToken = default);
    Task<Beneficiario?> ObtenerPorDniAsync(
        string dni,
        int? comiteId,
        CancellationToken cancellationToken = default);
    Task<bool> RegistrarAsync(
        Beneficiario beneficiario,
        string usuarioId,
        string motivo,
        CancellationToken cancellationToken = default,
        Guid? idLocal = null,
        string? huellaContenido = null);
    Task<bool> ActualizarAsync(
        int id,
        Beneficiario datos,
        string usuarioId,
        string motivo,
        int? comiteId,
        CancellationToken cancellationToken = default);
    Task<bool> InactivarAsync(
        int id,
        string usuarioId,
        string motivo,
        int? comiteId,
        CancellationToken cancellationToken = default);
}
