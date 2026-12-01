using Proyecto.Data.Interfaces;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Duplicados.Interfaces;

namespace Proyecto.Modules.Duplicados.Services;

public sealed class DuplicateDetectionService(
    IUnitOfWork unitOfWork) : IDuplicateDetectionService
{
    public async Task<bool> DniActivoExisteAsync(
        string dni,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dni);
        if (dni.Length != 8 || !dni.All(char.IsAsciiDigit))
        {
            throw new ArgumentException("El DNI debe contener exactamente 8 digitos.", nameof(dni));
        }

        return await unitOfWork.Repository<Beneficiario>().AnyAsync(
            beneficiario => beneficiario.Dni == dni && beneficiario.Activo,
            cancellationToken);
    }
}
