using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.InscripcionDigital.Entities;

namespace Proyecto.Modules.InscripcionDigital.Services;

/// <summary>
/// Generación de notificaciones ciudadanas desde los servicios de solicitud.
/// Es estático (como BitacoraHelper) para integrarse sin cambiar constructores.
/// El caller ejecuta SaveChanges; aquí solo se agregan entidades.
/// La unicidad (Dni+Tipo+Seguimiento) se protege además con índice único filtrado.
/// </summary>
public static class NotificacionCiudadanoHelper
{
    public static async Task RegistrarAsync(
        AppDbContext context,
        string dni,
        TipoNotificacionCiudadano tipo,
        string titulo,
        string mensaje,
        TipoSolicitudBitacora? solicitudTipo,
        string? numeroSeguimiento,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dni);

        // Evitar duplicados del mismo evento sobre el mismo trámite
        if (numeroSeguimiento is not null)
        {
            var yaExiste = await context.NotificacionesCiudadano
                .AsNoTracking()
                .AnyAsync(n => n.Dni == dni
                    && n.Tipo == tipo
                    && n.NumeroSeguimiento == numeroSeguimiento, ct);
            if (yaExiste) return;
        }

        context.NotificacionesCiudadano.Add(new NotificacionCiudadano
        {
            Dni = dni,
            Titulo = titulo,
            Mensaje = mensaje,
            Tipo = tipo,
            SolicitudTipo = solicitudTipo,
            NumeroSeguimiento = numeroSeguimiento,
            Leida = false,
            FechaCreacionUtc = DateTimeOffset.UtcNow
        });
    }

    internal static (string Titulo, string Mensaje) Textos(
        TipoNotificacionCiudadano tipo, TipoSolicitudBitacora tipoSolicitud) =>
        tipo switch
        {
            TipoNotificacionCiudadano.SolicitudPresentada => (
                "Solicitud presentada",
                "Tu solicitud ha sido registrada correctamente. Puedes consultar su estado desde Mis solicitudes."),
            TipoNotificacionCiudadano.SolicitudObservada => (
                $"Solicitud con observaciones",
                "Tu solicitud tiene observaciones. Ingresa al portal para revisar los motivos y realizar la subsanación."),
            TipoNotificacionCiudadano.SolicitudAprobada => (
                "¡Solicitud aprobada!",
                "Tu solicitud ha sido aprobada. Ingresa al portal para consultar los detalles."),
            TipoNotificacionCiudadano.SolicitudRechazada => (
                "Solicitud rechazada",
                "Tu solicitud fue rechazada. Ingresa al portal para revisar el motivo informado por el personal municipal."),
            TipoNotificacionCiudadano.SubsanacionRecibida => (
                "Subsanación recibida",
                "Recibimos los documentos de tu subsanación. Tu solicitud volvió a revisión."),
            TipoNotificacionCiudadano.RevalidacionPendiente => (
                "Revalidación en proceso",
                "Tu solicitud de revalidación requiere atención. Consulta los documentos y pasos pendientes en el portal."),
            TipoNotificacionCiudadano.RevalidacionAprobada => (
                "Revalidación aprobada",
                "Tu revalidación fue aprobada por el personal municipal."),
            _ => ("Información", "Tenemos información sobre tus trámites. Ingresa al portal para consultarla.")
        };
}
