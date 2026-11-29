using Proyecto.Modules.Duplicados.Entities;

namespace Proyecto.Modules.Duplicados.Interfaces;

public interface IAlertasDuplicadosService
{
    Task<IReadOnlyList<AlertaDuplicado>> ListarAsync(
        CancellationToken cancellationToken = default);

    Task<bool> ConfirmarDuplicadoAsync(
        int alertaId,
        string usuarioId,
        CancellationToken cancellationToken = default);

    Task<bool> DescartarFalsoPositivoAsync(
        int alertaId,
        string usuarioId,
        CancellationToken cancellationToken = default);
}
