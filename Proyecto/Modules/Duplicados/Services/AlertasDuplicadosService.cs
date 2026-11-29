using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Duplicados.Entities;
using Proyecto.Modules.Duplicados.Interfaces;

namespace Proyecto.Modules.Duplicados.Services;

public sealed class AlertasDuplicadosService(AppDbContext context) : IAlertasDuplicadosService
{
    public async Task<IReadOnlyList<AlertaDuplicado>> ListarAsync(
        CancellationToken cancellationToken = default) =>
        await context.AlertasDuplicados
            .AsNoTracking()
            .Include(alerta => alerta.BeneficiarioExistente)
                .ThenInclude(beneficiario => beneficiario.Comite)
            .Include(alerta => alerta.ComiteSolicitado)
            .OrderByDescending(alerta => alerta.CreadaUtc)
            .ToListAsync(cancellationToken);

    public Task<bool> ConfirmarDuplicadoAsync(
        int alertaId,
        string usuarioId,
        CancellationToken cancellationToken = default) =>
        ResolverAsync(
            alertaId,
            EstadoAlertaDuplicado.DuplicadoConfirmado,
            usuarioId,
            cancellationToken);

    public Task<bool> DescartarFalsoPositivoAsync(
        int alertaId,
        string usuarioId,
        CancellationToken cancellationToken = default) =>
        ResolverAsync(
            alertaId,
            EstadoAlertaDuplicado.FalsoPositivo,
            usuarioId,
            cancellationToken);

    private async Task<bool> ResolverAsync(
        int alertaId,
        EstadoAlertaDuplicado estado,
        string usuarioId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);

        var fechaUtc = DateTimeOffset.UtcNow;
        var actualizadas = await context.AlertasDuplicados
            .Where(alerta => alerta.Id == alertaId
                && alerta.Estado == EstadoAlertaDuplicado.Pendiente)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(alerta => alerta.Estado, estado)
                    .SetProperty(alerta => alerta.ResueltaPorUsuarioId, usuarioId)
                    .SetProperty(alerta => alerta.ResueltaUtc, fechaUtc),
                cancellationToken);

        return actualizadas == 1;
    }
}
