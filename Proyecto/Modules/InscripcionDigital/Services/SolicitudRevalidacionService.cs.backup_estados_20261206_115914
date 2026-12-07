using System.Data;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Beneficiarios.Interfaces;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Interfaces;
using Proyecto.Modules.InscripcionDigital.Models;
using Proyecto.Modules.Revalidacion.Interfaces;

namespace Proyecto.Modules.InscripcionDigital.Services;

public sealed class SolicitudRevalidacionService(
    AppDbContext context,
    IBeneficiarioService beneficiarioService,
    IRevalidacionService revalidacionService) : ISolicitudRevalidacionService
{
    private static readonly EstadoSolicitud[] EstadosActivos =
        [EstadoSolicitud.Presentada, EstadoSolicitud.Observada, EstadoSolicitud.EnSubsanacion];

    public async Task<ResultadoPresentacion> PresentarAsync(
        PresentarRevalidacionDto dto, CancellationToken ct = default)
    {
        if (dto.Dni.Length != 8 || !dto.Dni.All(char.IsAsciiDigit))
            return new ResultadoPresentacion(false, null, "El DNI debe contener exactamente 8 dígitos.");

        // CF-02: Se verifica que el beneficiario esté activo antes de presentar la solicitud.
        // Deliberadamente no se bloquea si ya tiene revalidación vigente — el ciudadano
        // puede iniciar el trámite anticipadamente y el comité evalúa en contexto.
        // Verificar beneficiario activo
        var beneficiario = await beneficiarioService.ObtenerPorDniAsync(dto.Dni, null, ct);
        if (beneficiario is null || !beneficiario.Activo)
            return new ResultadoPresentacion(false, null,
                "No se encontró un beneficiario activo con ese DNI.");

        await using var tx = await context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var existente = await context.SolicitudesRevalidacion
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.BeneficiarioId == beneficiario.Id
                && EstadosActivos.Contains(s.Estado), ct);

        if (existente is not null)
            return new ResultadoPresentacion(false, existente.NumeroSeguimiento,
                "Ya existe una solicitud de revalidación activa para este beneficiario.");

        var ahora = DateTimeOffset.UtcNow;
        var solicitud = new SolicitudRevalidacion
        {
            BeneficiarioId = beneficiario.Id,
            Dni = dto.Dni,
            Telefono = dto.Telefono,
            DatosActualizados = dto.DatosActualizados,
            NumeroSeguimiento = BitacoraHelper.NumeroSeguimiento(),
            Estado = EstadoSolicitud.Presentada,
            OtpVerificado = dto.OtpVerificado,
            FechaPresentacion = ahora,
            FechaUltimaActividad = ahora,
            SesionCiudadanaToken = dto.SesionToken
        };

        context.SolicitudesRevalidacion.Add(solicitud);
        await context.SaveChangesAsync(ct);

        BitacoraHelper.Registrar(context,
            TipoSolicitudBitacora.Revalidacion, solicitud.Id,
            null, EstadoSolicitud.Presentada,
            dto.SesionToken?.ToString() ?? "ciudadano",
            TipoActorBitacora.Ciudadano);

        var textosPres = NotificacionCiudadanoHelper.Textos(
            TipoNotificacionCiudadano.SolicitudPresentada, TipoSolicitudBitacora.Revalidacion);
        await NotificacionCiudadanoHelper.RegistrarAsync(context,
            solicitud.Dni, TipoNotificacionCiudadano.SolicitudPresentada,
            textosPres.Titulo, textosPres.Mensaje,
            TipoSolicitudBitacora.Revalidacion, solicitud.NumeroSeguimiento, ct);

        // Marcar como leída la notificación oficial de revalidación pendiente:
        // al aprobarse el trámite, la opción quedará deshabilitada hasta el
        // próximo ciclo oficial.
        var notifPendiente = await context.NotificacionesCiudadano
            .Where(n => n.Dni == solicitud.Dni
                && n.Tipo == TipoNotificacionCiudadano.RevalidacionPendiente
                && !n.Leida)
            .ToListAsync(ct);
        foreach (var n in notifPendiente)
        {
            n.Leida = true;
            n.FechaLecturaUtc = DateTimeOffset.UtcNow;
        }

        await context.SaveChangesAsync(ct);

        await tx.CommitAsync(ct);
        return new ResultadoPresentacion(true, solicitud.NumeroSeguimiento, null);
    }

    public Task<SolicitudRevalidacion?> ObtenerAsync(int id, CancellationToken ct = default) =>
        context.SolicitudesRevalidacion
            .Include(s => s.Documentos)
            .Include(s => s.Beneficiario).ThenInclude(b => b.Comite)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<SolicitudRevalidacion?> ObtenerPorSeguimientoAsync(
        string numeroSeguimiento, CancellationToken ct = default) =>
        context.SolicitudesRevalidacion
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.NumeroSeguimiento == numeroSeguimiento, ct);

    private static readonly EstadoSolicitud[] EstadosActivosConSubsanada =
        [EstadoSolicitud.Presentada, EstadoSolicitud.Observada,
         EstadoSolicitud.EnSubsanacion, EstadoSolicitud.Subsanada];

    public async Task<IReadOnlyList<SolicitudRevalidacion>> ListarActivasAsync(
        int? comiteId, EstadoSolicitud? estado = null, string? dni = null, CancellationToken ct = default)
    {
        var estadosVisibles = new[] {
            EstadoSolicitud.Presentada, EstadoSolicitud.Observada,
            EstadoSolicitud.EnSubsanacion, EstadoSolicitud.Subsanada,
            EstadoSolicitud.Aprobada, EstadoSolicitud.Rechazada };
        var consulta = context.SolicitudesRevalidacion
            .AsNoTracking()
            .Include(s => s.Beneficiario).ThenInclude(b => b.Comite)
            .Where(s => estadosVisibles.Contains(s.Estado)
                && (comiteId == null || s.Beneficiario.ComiteId == comiteId));
        if (estado.HasValue)
            consulta = consulta.Where(s => s.Estado == estado.Value);
        if (!string.IsNullOrWhiteSpace(dni))
            consulta = consulta.Where(s => s.Dni == dni);
        return await consulta
            .OrderByDescending(s => s.FechaPresentacion)
            .ToListAsync(ct);
    }

    public Task<IReadOnlyList<SolicitudRevalidacion>> ListarPorDniAsync(
        string dni, CancellationToken ct = default) =>
        context.SolicitudesRevalidacion
            .AsNoTracking()
            .Include(s => s.Beneficiario)
            .Where(s => s.Dni == dni)
            .OrderByDescending(s => s.FechaPresentacion)
            .ToListAsync(ct)
            .ContinueWith<IReadOnlyList<SolicitudRevalidacion>>(t => t.Result, ct);

    public async Task<ResultadoAccion> AprobarAsync(
        int id, string usuarioId, string? ip, CancellationToken ct = default)
    {
        var solicitud = await context.SolicitudesRevalidacion
            .Include(s => s.Beneficiario)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

        if (solicitud is null) return new ResultadoAccion(false, "Solicitud no encontrada.");
        if (solicitud.Estado is not (EstadoSolicitud.Presentada or EstadoSolicitud.Subsanada))
            return new ResultadoAccion(false, "La solicitud no está en un estado aprobable.");

        var revalidado = await revalidacionService.RevalidarAsync(
            solicitud.BeneficiarioId, usuarioId, comiteId: null, ct);

        var anterior = solicitud.Estado;
        string? notaBitacora = null;

        if (revalidado)
        {
            solicitud.Estado = EstadoSolicitud.Aprobada;
        }
        else
        {
            solicitud.Estado = EstadoSolicitud.Observada;
            solicitud.MotivoObservacion =
                "El ciclo de revalidación ya no estaba disponible. Verificar estado del beneficiario.";
            notaBitacora = solicitud.MotivoObservacion;
        }

        solicitud.UsuarioRevisionId = usuarioId;
        solicitud.FechaResolucion = DateTimeOffset.UtcNow;
        solicitud.FechaUltimaActividad = DateTimeOffset.UtcNow;

        BitacoraHelper.Registrar(context,
            TipoSolicitudBitacora.Revalidacion, solicitud.Id,
            anterior, solicitud.Estado, usuarioId, TipoActorBitacora.PersonalMunicipal, ip, notaBitacora);

        var tipoNotif = revalidado
            ? TipoNotificacionCiudadano.RevalidacionAprobada
            : TipoNotificacionCiudadano.SolicitudObservada;
        var textosReval = NotificacionCiudadanoHelper.Textos(tipoNotif, TipoSolicitudBitacora.Revalidacion);
        await NotificacionCiudadanoHelper.RegistrarAsync(context,
            solicitud.Dni, tipoNotif,
            textosReval.Titulo, textosReval.Mensaje,
            TipoSolicitudBitacora.Revalidacion, solicitud.NumeroSeguimiento, ct);

        await context.SaveChangesAsync(ct);
        return revalidado
            ? new ResultadoAccion(true, null)
            : new ResultadoAccion(false, solicitud.MotivoObservacion);
    }

    public async Task<ResultadoAccion> ObservarAsync(
        int id, string motivo, string usuarioId, string? ip, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            return new ResultadoAccion(false, "Debe indicar un motivo.");

        var solicitud = await context.SolicitudesRevalidacion
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (solicitud is null) return new ResultadoAccion(false, "Solicitud no encontrada.");
        if (solicitud.Estado is not (EstadoSolicitud.Presentada or EstadoSolicitud.Subsanada))
            return new ResultadoAccion(false, "Solo se puede observar una solicitud presentada o subsanada.");

        var anterior = solicitud.Estado;
        solicitud.Estado = EstadoSolicitud.Observada;
        solicitud.MotivoObservacion = motivo;
        solicitud.UsuarioRevisionId = usuarioId;
        solicitud.FechaUltimaActividad = DateTimeOffset.UtcNow;

        BitacoraHelper.Registrar(context,
            TipoSolicitudBitacora.Revalidacion, solicitud.Id,
            anterior, EstadoSolicitud.Observada, usuarioId, TipoActorBitacora.PersonalMunicipal, ip, motivo);

        await context.SaveChangesAsync(ct);
        return new ResultadoAccion(true, null);
    }

    public async Task<ResultadoAccion> RechazarAsync(
        int id, string motivo, string usuarioId, string? ip, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            return new ResultadoAccion(false, "Debe indicar un motivo de rechazo.");

        var solicitud = await context.SolicitudesRevalidacion
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (solicitud is null) return new ResultadoAccion(false, "Solicitud no encontrada.");
        if (solicitud.Estado is EstadoSolicitud.Aprobada or EstadoSolicitud.Rechazada)
            return new ResultadoAccion(false, "La solicitud ya fue resuelta.");

        var anterior = solicitud.Estado;
        solicitud.Estado = EstadoSolicitud.Rechazada;
        solicitud.MotivoRechazo = motivo;
        solicitud.UsuarioRevisionId = usuarioId;
        solicitud.FechaResolucion = DateTimeOffset.UtcNow;
        solicitud.FechaUltimaActividad = DateTimeOffset.UtcNow;

        BitacoraHelper.Registrar(context,
            TipoSolicitudBitacora.Revalidacion, solicitud.Id,
            anterior, EstadoSolicitud.Rechazada, usuarioId, TipoActorBitacora.PersonalMunicipal, ip, motivo);

        await context.SaveChangesAsync(ct);
        return new ResultadoAccion(true, null);
    }

    /// <summary>La subsanación se autoriza por DNI de la sesión, no por token.</summary>
    public async Task<ResultadoAccion> IniciarSubsanacionAsync(
        int id, string dni, string? ip, CancellationToken ct = default)
    {
        var solicitud = await context.SolicitudesRevalidacion
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (solicitud is null) return new ResultadoAccion(false, "Solicitud no encontrada.");
        if (solicitud.Dni != dni)
            return new ResultadoAccion(false, "No tiene permisos sobre esta solicitud.");
        if (solicitud.Estado != EstadoSolicitud.Observada)
            return new ResultadoAccion(false, "Solo se puede subsanar una solicitud observada.");

        solicitud.Estado = EstadoSolicitud.EnSubsanacion;
        solicitud.FechaUltimaActividad = DateTimeOffset.UtcNow;

        BitacoraHelper.Registrar(context,
            TipoSolicitudBitacora.Revalidacion, solicitud.Id,
            EstadoSolicitud.Observada, EstadoSolicitud.EnSubsanacion,
            $"ciudadano:{dni}", TipoActorBitacora.Ciudadano, ip);

        await context.SaveChangesAsync(ct);
        return new ResultadoAccion(true, null);
    }

    public async Task<ResultadoAccion> CompletarSubsanacionAsync(
        int id, string dni, string? ip, CancellationToken ct = default)
    {
        var solicitud = await context.SolicitudesRevalidacion
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (solicitud is null) return new ResultadoAccion(false, "Solicitud no encontrada.");
        if (solicitud.Dni != dni)
            return new ResultadoAccion(false, "No tiene permisos sobre esta solicitud.");
        if (solicitud.Estado != EstadoSolicitud.EnSubsanacion)
            return new ResultadoAccion(false, "La solicitud no está en proceso de subsanación.");

        solicitud.Estado = EstadoSolicitud.Subsanada;
        solicitud.FechaUltimaActividad = DateTimeOffset.UtcNow;

        BitacoraHelper.Registrar(context,
            TipoSolicitudBitacora.Revalidacion, solicitud.Id,
            EstadoSolicitud.EnSubsanacion, EstadoSolicitud.Subsanada,
            $"ciudadano:{dni}", TipoActorBitacora.Ciudadano, ip);

        await context.SaveChangesAsync(ct);
        return new ResultadoAccion(true, null);
    }
}
