using System.Data;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Beneficiarios.Interfaces;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Interfaces;
using Proyecto.Modules.InscripcionDigital.Models;

namespace Proyecto.Modules.InscripcionDigital.Services;

/// <summary>
/// Servicio de solicitudes de inscripción digital del portal ciudadano.
/// 
/// INTEGRACIÓN CON OTROS MÓDULOS:
/// - Este servicio NO llama a NotificacionesService directamente. El módulo
///   usa INotificador para OTP. Las notificaciones de la cola de revalidación
///   del padrón son responsabilidad de NotificacionesService y no aplican aquí.
/// - Este servicio NO llama a IAuditoriaService.RegistrarCambioAsync. La
///   bitácora del portal ciudadano usa BitacoraInscripcionDigital, que es
///   independiente del HistorialCambio del padrón. IAuditoriaService solo lo
///   invoca BeneficiarioService cuando crea el beneficiario en AprobarAsync.
/// </summary>
public sealed class SolicitudInscripcionService(
    AppDbContext context,
    IBeneficiarioService beneficiarioService) : ISolicitudInscripcionService
{
    private static readonly EstadoSolicitud[] EstadosActivos =
        [EstadoSolicitud.Presentada, EstadoSolicitud.Observada, EstadoSolicitud.EnSubsanacion];

    public async Task<ResultadoPresentacion> PresentarAsync(
        PresentarInscripcionDto dto, CancellationToken ct = default)
    {
        if (dto.Dni.Length != 8 || !dto.Dni.All(char.IsAsciiDigit))
            return new ResultadoPresentacion(false, null, "El DNI debe contener exactamente 8 dígitos.");

        await using var tx = await context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, ct);

        // Verificar si ya existe solicitud activa para este DNI
        var existente = await context.SolicitudesInscripcion
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Dni == dto.Dni
                && EstadosActivos.Contains(s.Estado), ct);

        if (existente is not null)
            return new ResultadoPresentacion(false, existente.NumeroSeguimiento,
                "Ya existe una solicitud activa para este DNI.");

        var ahora = DateTimeOffset.UtcNow;
        var solicitud = new SolicitudInscripcion
        {
            Dni = dto.Dni,
            Nombres = dto.Nombres,
            Apellidos = dto.Apellidos,
            FechaNacimiento = dto.FechaNacimiento,
            Telefono = dto.Telefono,
            Direccion = dto.Direccion,
            ComiteId = dto.ComiteId,
            ProgramaId = dto.ProgramaId,
            NumeroSeguimiento = BitacoraHelper.NumeroSeguimiento(),
            Estado = EstadoSolicitud.Presentada,
            OtpVerificado = dto.OtpVerificado,
            FechaPresentacion = ahora,
            FechaUltimaActividad = ahora,
            SesionCiudadanaToken = dto.SesionToken
        };

        context.SolicitudesInscripcion.Add(solicitud);
        await context.SaveChangesAsync(ct);

        BitacoraHelper.Registrar(context,
            TipoSolicitudBitacora.Inscripcion, solicitud.Id,
            null, EstadoSolicitud.Presentada,
            dto.SesionToken?.ToString() ?? "ciudadano",
            TipoActorBitacora.Ciudadano);

        var textosPresentada = NotificacionCiudadanoHelper.Textos(
            TipoNotificacionCiudadano.SolicitudPresentada, TipoSolicitudBitacora.Inscripcion);
        await NotificacionCiudadanoHelper.RegistrarAsync(context,
            solicitud.Dni, TipoNotificacionCiudadano.SolicitudPresentada,
            textosPresentada.Titulo, textosPresentada.Mensaje,
            TipoSolicitudBitacora.Inscripcion, solicitud.NumeroSeguimiento, ct);

        await context.SaveChangesAsync(ct);

        await tx.CommitAsync(ct);
        return new ResultadoPresentacion(true, solicitud.NumeroSeguimiento, null);
    }

    public Task<SolicitudInscripcion?> ObtenerAsync(int id, CancellationToken ct = default) =>
        context.SolicitudesInscripcion
            .Include(s => s.Documentos)
            .Include(s => s.Comite)
            .Include(s => s.Programa)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<SolicitudInscripcion?> ObtenerPorSeguimientoAsync(
        string numeroSeguimiento, CancellationToken ct = default) =>
        context.SolicitudesInscripcion
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.NumeroSeguimiento == numeroSeguimiento, ct);

    private static readonly EstadoSolicitud[] EstadosActivosConSubsanada =
        [EstadoSolicitud.Presentada, EstadoSolicitud.Observada,
         EstadoSolicitud.EnSubsanacion, EstadoSolicitud.Subsanada];

    public async Task<IReadOnlyList<SolicitudInscripcion>> ListarActivasAsync(
        int? comiteId, EstadoSolicitud? estado = null, string? dni = null, CancellationToken ct = default)
    {
        var estadosVisibles = new[] {
            EstadoSolicitud.Presentada, EstadoSolicitud.Observada,
            EstadoSolicitud.EnSubsanacion, EstadoSolicitud.Subsanada,
            EstadoSolicitud.Aprobada, EstadoSolicitud.Rechazada };
        var consulta = context.SolicitudesInscripcion
            .AsNoTracking()
            .Include(s => s.Comite)
            .Where(s => estadosVisibles.Contains(s.Estado)
                && (comiteId == null || s.ComiteId == comiteId));
        if (estado.HasValue)
            consulta = consulta.Where(s => s.Estado == estado.Value);
        if (!string.IsNullOrWhiteSpace(dni))
            consulta = consulta.Where(s => s.Dni == dni);
        return await consulta
            .OrderByDescending(s => s.FechaPresentacion)
            .ToListAsync(ct);
    }

    public Task<IReadOnlyList<SolicitudInscripcion>> ListarPorDniAsync(
        string dni, CancellationToken ct = default) =>
        context.SolicitudesInscripcion
            .AsNoTracking()
            .Include(s => s.Comite)
            .Where(s => s.Dni == dni)
            .OrderByDescending(s => s.FechaPresentacion)
            .ToListAsync(ct)
            .ContinueWith<IReadOnlyList<SolicitudInscripcion>>(t => t.Result, ct);

    public async Task<ResultadoAccion> AprobarAsync(
        int id, string usuarioId, string? ip, CancellationToken ct = default)
    {
        var solicitud = await context.SolicitudesInscripcion
            .FirstOrDefaultAsync(s => s.Id == id, ct);

        if (solicitud is null) return new ResultadoAccion(false, "Solicitud no encontrada.");
        if (solicitud.Estado is not (EstadoSolicitud.Presentada or EstadoSolicitud.Subsanada))
            return new ResultadoAccion(false, "La solicitud no está en un estado aprobable.");

        var beneficiario = new Beneficiario
        {
            Dni = solicitud.Dni,
            Nombres = solicitud.Nombres,
            Apellidos = solicitud.Apellidos,
            Direccion = solicitud.Direccion,
            ComiteId = solicitud.ComiteId ?? 0,
            Activo = true
        };

        if (solicitud.ComiteId is null)
            return new ResultadoAccion(false, "La solicitud no tiene comité asignado. Obsérvela para asignarlo.");

        var registrado = await beneficiarioService.RegistrarAsync(
            beneficiario, usuarioId,
            $"Alta por solicitud digital #{solicitud.Id}", ct);

        var anterior = solicitud.Estado;
        if (registrado)
        {
            solicitud.Estado = EstadoSolicitud.Aprobada;
            solicitud.BeneficiarioAprobadoId = beneficiario.Id;
        }
        else
        {
            solicitud.Estado = EstadoSolicitud.Observada;
            solicitud.MotivoObservacion =
                "El DNI ya tiene una inscripción activa en el padrón. Verificar antes de aprobar.";
        }

        solicitud.UsuarioRevisionId = usuarioId;
        solicitud.FechaResolucion = DateTimeOffset.UtcNow;
        solicitud.FechaUltimaActividad = DateTimeOffset.UtcNow;

        BitacoraHelper.Registrar(context,
            TipoSolicitudBitacora.Inscripcion, solicitud.Id,
            anterior, solicitud.Estado, usuarioId, TipoActorBitacora.PersonalMunicipal, ip,
            registrado ? null : solicitud.MotivoObservacion);

        if (registrado)
        {
            var textos = NotificacionCiudadanoHelper.Textos(
                TipoNotificacionCiudadano.SolicitudAprobada, TipoSolicitudBitacora.Inscripcion);
            await NotificacionCiudadanoHelper.RegistrarAsync(context,
                solicitud.Dni, TipoNotificacionCiudadano.SolicitudAprobada,
                textos.Titulo, textos.Mensaje,
                TipoSolicitudBitacora.Inscripcion, solicitud.NumeroSeguimiento, ct);
        }
        else
        {
            var textos = NotificacionCiudadanoHelper.Textos(
                TipoNotificacionCiudadano.SolicitudObservada, TipoSolicitudBitacora.Inscripcion);
            await NotificacionCiudadanoHelper.RegistrarAsync(context,
                solicitud.Dni, TipoNotificacionCiudadano.SolicitudObservada,
                textos.Titulo, textos.Mensaje,
                TipoSolicitudBitacora.Inscripcion, solicitud.NumeroSeguimiento, ct);
        }

        await context.SaveChangesAsync(ct);
        return registrado
            ? new ResultadoAccion(true, null)
            : new ResultadoAccion(false, solicitud.MotivoObservacion);
    }

    public async Task<ResultadoAccion> ObservarAsync(
        int id, string motivo, string usuarioId, string? ip, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            return new ResultadoAccion(false, "Debe indicar un motivo de observación.");

        var solicitud = await context.SolicitudesInscripcion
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
            TipoSolicitudBitacora.Inscripcion, solicitud.Id,
            anterior, EstadoSolicitud.Observada, usuarioId, TipoActorBitacora.PersonalMunicipal, ip, motivo);

        var textosObs = NotificacionCiudadanoHelper.Textos(
            TipoNotificacionCiudadano.SolicitudObservada, TipoSolicitudBitacora.Inscripcion);
        await NotificacionCiudadanoHelper.RegistrarAsync(context,
            solicitud.Dni, TipoNotificacionCiudadano.SolicitudObservada,
            textosObs.Titulo, textosObs.Mensaje,
            TipoSolicitudBitacora.Inscripcion, solicitud.NumeroSeguimiento, ct);

        await context.SaveChangesAsync(ct);
        return new ResultadoAccion(true, null);
    }

    public async Task<ResultadoAccion> RechazarAsync(
        int id, string motivo, string usuarioId, string? ip, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            return new ResultadoAccion(false, "Debe indicar un motivo de rechazo.");

        var solicitud = await context.SolicitudesInscripcion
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
            TipoSolicitudBitacora.Inscripcion, solicitud.Id,
            anterior, EstadoSolicitud.Rechazada, usuarioId, TipoActorBitacora.PersonalMunicipal, ip, motivo);

        var textosRech = NotificacionCiudadanoHelper.Textos(
            TipoNotificacionCiudadano.SolicitudRechazada, TipoSolicitudBitacora.Inscripcion);
        await NotificacionCiudadanoHelper.RegistrarAsync(context,
            solicitud.Dni, TipoNotificacionCiudadano.SolicitudRechazada,
            textosRech.Titulo, textosRech.Mensaje,
            TipoSolicitudBitacora.Inscripcion, solicitud.NumeroSeguimiento, ct);

        await context.SaveChangesAsync(ct);
        return new ResultadoAccion(true, null);
    }

    /// <summary>La subsanación se autoriza por DNI de la sesión, no por token,
    /// porque la sesión caduca y el ciudadano vuelve a identificarse.</summary>
    public async Task<ResultadoAccion> IniciarSubsanacionAsync(
        int id, string dni, string? ip, CancellationToken ct = default)
    {
        var solicitud = await context.SolicitudesInscripcion
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (solicitud is null) return new ResultadoAccion(false, "Solicitud no encontrada.");
        if (solicitud.Dni != dni)
            return new ResultadoAccion(false, "No tiene permisos sobre esta solicitud.");
        if (solicitud.Estado != EstadoSolicitud.Observada)
            return new ResultadoAccion(false, "Solo se puede subsanar una solicitud observada.");

        solicitud.Estado = EstadoSolicitud.EnSubsanacion;
        solicitud.FechaUltimaActividad = DateTimeOffset.UtcNow;

        BitacoraHelper.Registrar(context,
            TipoSolicitudBitacora.Inscripcion, solicitud.Id,
            EstadoSolicitud.Observada, EstadoSolicitud.EnSubsanacion,
            $"ciudadano:{dni}", TipoActorBitacora.Ciudadano, ip);

        await context.SaveChangesAsync(ct);
        return new ResultadoAccion(true, null);
    }

    public async Task<ResultadoAccion> CompletarSubsanacionAsync(
        int id, string dni, string? ip, CancellationToken ct = default)
    {
        var solicitud = await context.SolicitudesInscripcion
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (solicitud is null) return new ResultadoAccion(false, "Solicitud no encontrada.");
        if (solicitud.Dni != dni)
            return new ResultadoAccion(false, "No tiene permisos sobre esta solicitud.");
        if (solicitud.Estado != EstadoSolicitud.EnSubsanacion)
            return new ResultadoAccion(false, "La solicitud no está en proceso de subsanación.");

        solicitud.Estado = EstadoSolicitud.Subsanada;
        solicitud.FechaUltimaActividad = DateTimeOffset.UtcNow;

        BitacoraHelper.Registrar(context,
            TipoSolicitudBitacora.Inscripcion, solicitud.Id,
            EstadoSolicitud.EnSubsanacion, EstadoSolicitud.Subsanada,
            $"ciudadano:{dni}", TipoActorBitacora.Ciudadano, ip);

        var textosSub = NotificacionCiudadanoHelper.Textos(
            TipoNotificacionCiudadano.SubsanacionRecibida, TipoSolicitudBitacora.Inscripcion);
        await NotificacionCiudadanoHelper.RegistrarAsync(context,
            solicitud.Dni, TipoNotificacionCiudadano.SubsanacionRecibida,
            textosSub.Titulo, textosSub.Mensaje,
            TipoSolicitudBitacora.Inscripcion, solicitud.NumeroSeguimiento, ct);

        await context.SaveChangesAsync(ct);
        return new ResultadoAccion(true, null);
    }
}
