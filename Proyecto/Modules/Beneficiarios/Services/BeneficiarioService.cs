using System.Data;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data.Interfaces;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Beneficiarios.Interfaces;
using Proyecto.Modules.Beneficiarios.Models;
using Proyecto.Modules.Duplicados.Entities;
using Proyecto.Modules.Reportes.Services;
using Proyecto.Shared.Auditoria;

namespace Proyecto.Modules.Beneficiarios.Services;

public sealed class BeneficiarioService(
    IUnitOfWork unitOfWork,
    IAuditoriaService auditoriaService,
    ReportCacheVersion? reportCacheVersion = null) : IBeneficiarioService
{
    private static readonly Expression<Func<Beneficiario, BeneficiarioDto>> ProyeccionApi =
        beneficiario => new BeneficiarioDto
        {
            Id = beneficiario.Id,
            Dni = beneficiario.Dni,
            Nombres = beneficiario.Nombres,
            Apellidos = beneficiario.Apellidos,
            Direccion = beneficiario.Direccion,
            ComiteId = beneficiario.ComiteId,
            ProgramaId = null,
            Activo = beneficiario.Activo
        };

    public async Task<(IReadOnlyList<BeneficiarioDto> Beneficiarios, int Total)> ListarApiAsync(
        int? comiteId,
        int pagina,
        int tamano,
        CancellationToken cancellationToken = default)
    {
        var beneficiarios = unitOfWork.Repository<Beneficiario>().Query()
            .AsNoTracking()
            .Where(beneficiario => comiteId == null || beneficiario.ComiteId == comiteId.Value);
        var total = await beneficiarios.CountAsync(cancellationToken);
        var desplazamiento = ((long)pagina - 1) * tamano;
        if (desplazamiento > int.MaxValue)
        {
            return (Array.Empty<BeneficiarioDto>(), total);
        }

        var elementos = await beneficiarios
            .OrderBy(beneficiario => beneficiario.Id)
            .Skip((int)desplazamiento)
            .Take(tamano)
            .Select(ProyeccionApi)
            .ToListAsync(cancellationToken);

        return (elementos, total);
    }

    public Task<BeneficiarioDto?> ObtenerApiAsync(
        int id,
        int? comiteId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.Repository<Beneficiario>().Query()
            .AsNoTracking()
            .Where(beneficiario => beneficiario.Id == id
                && (comiteId == null || beneficiario.ComiteId == comiteId.Value))
            .Select(ProyeccionApi)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<BeneficiarioDto?> ObtenerApiPorDniAsync(
        string dni,
        int? comiteId,
        CancellationToken cancellationToken = default)
    {
        ValidarDni(dni);
        return unitOfWork.Repository<Beneficiario>().Query()
            .AsNoTracking()
            .Where(beneficiario => beneficiario.Dni == dni
                && (comiteId == null || beneficiario.ComiteId == comiteId.Value))
            .Select(ProyeccionApi)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<Beneficiario>> ListarAsync(
        int? comiteId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.Repository<Beneficiario>().ListAsync(
            beneficiario => comiteId == null || beneficiario.ComiteId == comiteId,
            cancellationToken);

    public Task<Beneficiario?> ObtenerAsync(
        int id,
        int? comiteId,
        CancellationToken cancellationToken = default) =>
        ObtenerEntidadAsync(id, comiteId, cancellationToken);

    private async Task<Beneficiario?> ObtenerEntidadAsync(
        int id,
        int? comiteId,
        CancellationToken cancellationToken)
    {
        var beneficiario = await unitOfWork.Repository<Beneficiario>()
            .GetByIdAsync(cancellationToken, id);
        return comiteId == null || beneficiario?.ComiteId == comiteId
            ? beneficiario
            : null;
    }

    public async Task<Beneficiario?> ObtenerPorDniAsync(
        string dni,
        int? comiteId,
        CancellationToken cancellationToken = default)
    {
        ValidarDni(dni);
        return await unitOfWork.Repository<Beneficiario>().Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                beneficiario => beneficiario.Dni == dni
                    && (comiteId == null || beneficiario.ComiteId == comiteId.Value),
                cancellationToken);
    }

    public async Task<bool> RegistrarAsync(
        Beneficiario beneficiario,
        string usuarioId,
        string motivo,
        CancellationToken cancellationToken = default,
        Guid? idLocal = null,
        string? huellaContenido = null)
    {
        ValidarDni(beneficiario.Dni);
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        ArgumentException.ThrowIfNullOrWhiteSpace(motivo);
        if (idLocal.HasValue != !string.IsNullOrWhiteSpace(huellaContenido))
        {
            throw new ArgumentException(
                "La clave local y la huella del contenido deben proporcionarse juntas.");
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(
            cancellationToken,
            IsolationLevel.Serializable);

        var repository = unitOfWork.Repository<Beneficiario>();
        var existente = (await repository.ListAsync(
                existente => existente.Dni == beneficiario.Dni && existente.Activo,
                cancellationToken))
            .FirstOrDefault();
        if (existente is not null)
        {
            await unitOfWork.Repository<AlertaDuplicado>().AddAsync(
                new AlertaDuplicado
                {
                    BeneficiarioId = existente.Id,
                    ComiteSolicitadoId = beneficiario.ComiteId,
                    Dni = beneficiario.Dni,
                    NombresSolicitados = beneficiario.Nombres,
                    ApellidosSolicitados = beneficiario.Apellidos,
                    DireccionSolicitada = beneficiario.Direccion,
                    UsuarioReportaId = usuarioId,
                    CreadaUtc = DateTimeOffset.UtcNow,
                    Estado = EstadoAlertaDuplicado.Pendiente
                },
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        beneficiario.Activo = true;

        await repository.AddAsync(beneficiario, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (idLocal.HasValue)
        {
            await unitOfWork.Repository<RegistroOfflineBeneficiario>().AddAsync(
                new RegistroOfflineBeneficiario
                {
                    UsuarioId = usuarioId,
                    IdLocal = idLocal.Value,
                    BeneficiarioId = beneficiario.Id,
                    HuellaContenido = huellaContenido!,
                    CreadoUtc = DateTimeOffset.UtcNow
                },
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        await auditoriaService.RegistrarCambioAsync(
            new AuditEntry(usuarioId, beneficiario.Id, "Alta", motivo),
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        reportCacheVersion?.Invalidate();
        return true;
    }

    public async Task<bool> ActualizarAsync(
        int id,
        Beneficiario datos,
        string usuarioId,
        string motivo,
        int? comiteId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        if (string.IsNullOrWhiteSpace(motivo))
        {
            return false;
        }
        ValidarDni(datos.Dni);

        await using var transaction = await unitOfWork.BeginTransactionAsync(
            cancellationToken,
            IsolationLevel.Serializable);

        var repository = unitOfWork.Repository<Beneficiario>();
        var existente = await repository.GetByIdAsync(cancellationToken, id);
        if (existente is null
            || !existente.Activo
            || (comiteId != null && existente.ComiteId != comiteId))
        {
            return false;
        }

        if (!string.Equals(existente.Dni, datos.Dni, StringComparison.Ordinal)
            && await repository.AnyAsync(
                beneficiario => beneficiario.Dni == datos.Dni && beneficiario.Activo,
                cancellationToken))
        {
            return false;
        }

        existente.Dni = datos.Dni;
        existente.Nombres = datos.Nombres;
        existente.Apellidos = datos.Apellidos;
        existente.Direccion = datos.Direccion;
        existente.ComiteId = datos.ComiteId;
        if (datos.Programas.Count > 0)
        {
            existente.Programas = datos.Programas;
        }

        repository.Update(existente);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditoriaService.RegistrarCambioAsync(
            new AuditEntry(usuarioId, existente.Id, "Actualizacion", motivo),
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        reportCacheVersion?.Invalidate();
        return true;
    }

    public async Task<bool> InactivarAsync(
        int id,
        string usuarioId,
        string motivo,
        int? comiteId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        if (string.IsNullOrWhiteSpace(motivo))
        {
            return false;
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(
            cancellationToken,
            IsolationLevel.Serializable);

        var repository = unitOfWork.Repository<Beneficiario>();
        var existente = await repository.GetByIdAsync(cancellationToken, id);
        if (existente is null
            || !existente.Activo
            || (comiteId != null && existente.ComiteId != comiteId))
        {
            return false;
        }

        existente.Activo = false;
        repository.Update(existente);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await auditoriaService.RegistrarCambioAsync(
            new AuditEntry(usuarioId, existente.Id, "Inactivacion", motivo),
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        reportCacheVersion?.Invalidate();
        return true;
    }

    private static void ValidarDni(string dni)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dni);
        if (dni.Length != 8 || !dni.All(char.IsAsciiDigit))
        {
            throw new ArgumentException("El DNI debe contener exactamente 8 digitos.", nameof(dni));
        }
    }
}
