using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Interfaces;

namespace Proyecto.Modules.InscripcionDigital.Services;

public sealed class NotificacionCiudadanoService(AppDbContext context)
    : INotificacionCiudadanoService
{
    public Task<IReadOnlyList<NotificacionCiudadano>> ListarPorDniAsync(
        string dni, CancellationToken ct = default) =>
        context.NotificacionesCiudadano
            .AsNoTracking()
            .Where(n => n.Dni == dni)
            .OrderByDescending(n => n.Leida)        // no leídas primero
            .ThenByDescending(n => n.FechaCreacionUtc)
            .ToListAsync(ct)
            .ContinueWith<IReadOnlyList<NotificacionCiudadano>>(t => t.Result, ct);

    public Task<int> ContarNoLeidasAsync(string dni, CancellationToken ct = default) =>
        context.NotificacionesCiudadano
            .AsNoTracking()
            .CountAsync(n => n.Dni == dni && !n.Leida, ct);

    public async Task<bool> MarcarLeidaAsync(int id, string dni, CancellationToken ct = default)
    {
        // Verificación de titularidad: solo el DNI destinatario puede marcarla
        var notificacion = await context.NotificacionesCiudadano
            .FirstOrDefaultAsync(n => n.Id == id && n.Dni == dni, ct);
        if (notificacion is null || notificacion.Leida) return false;

        notificacion.Leida = true;
        notificacion.FechaLecturaUtc = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<int> MarcarTodasLeidasAsync(string dni, CancellationToken ct = default)
    {
        var sinLeer = await context.NotificacionesCiudadano
            .Where(n => n.Dni == dni && !n.Leida)
            .ToListAsync(ct);
        foreach (var n in sinLeer)
        {
            n.Leida = true;
            n.FechaLecturaUtc = DateTimeOffset.UtcNow;
        }
        await context.SaveChangesAsync(ct);
        return sinLeer.Count;
    }

    public Task<IReadOnlyList<NotificacionCiudadano>> UltimasAsync(
        string dni, int cantidad = 5, CancellationToken ct = default) =>
        context.NotificacionesCiudadano
            .AsNoTracking()
            .Where(n => n.Dni == dni)
            .OrderByDescending(n => n.FechaCreacionUtc)
            .Take(cantidad)
            .ToListAsync(ct)
            .ContinueWith<IReadOnlyList<NotificacionCiudadano>>(t => t.Result, ct);
}
