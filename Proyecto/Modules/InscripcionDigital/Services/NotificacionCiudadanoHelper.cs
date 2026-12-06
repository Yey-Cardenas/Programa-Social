using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.InscripcionDigital.Entities;

namespace Proyecto.Modules.InscripcionDigital.Services;

/// <summary>
/// GeneraciÃ³n de notificaciones ciudadanas desde los servicios de solicitud.
/// Es estÃ¡tico (como BitacoraHelper) para integrarse sin cambiar constructores.
/// El caller ejecuta SaveChanges; aquÃ­ solo se agregan entidades.
/// La unicidad (Dni+Tipo+Seguimiento) se protege ademÃ¡s con Ã­ndice Ãºnico filtrado.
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

        // Evitar duplicados del mismo evento sobre el mismo trÃ¡mite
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
                "Tu solicitud tiene observaciones. Ingresa al portal para revisar los motivos y realizar la subsanaciÃ³n."),
            TipoNotificacionCiudadano.SolicitudAprobada => (
                "Â¡Solicitud aprobada!",
                "Tu solicitud ha sido aprobada. Ingresa al portal para consultar los detalles."),
            TipoNotificacionCiudadano.SolicitudRechazada => (
                "Solicitud rechazada",
                "Tu solicitud fue rechazada. Ingresa al portal para revisar el motivo informado por el personal municipal."),
            TipoNotificacionCiudadano.SubsanacionRecibida => (
                "SubsanaciÃ³n recibida",
                "Recibimos los documentos de tu subsanaciÃ³n. Tu solicitud volviÃ³ a revisiÃ³n."),
            TipoNotificacionCiudadano.RevalidacionPendiente => (
                "RevalidaciÃ³n en proceso",
                "Tu solicitud de revalidaciÃ³n requiere atenciÃ³n. Consulta los documentos y pasos pendientes en el portal."),
            TipoNotificacionCiudadano.RevalidacionAprobada => (
                "RevalidaciÃ³n aprobada",
                "Tu revalidaciÃ³n fue aprobada por el personal municipal."),
            _ => ("InformaciÃ³n", "Tenemos informaciÃ³n sobre tus trÃ¡mites. Ingresa al portal para consultarla.")
        };
}
