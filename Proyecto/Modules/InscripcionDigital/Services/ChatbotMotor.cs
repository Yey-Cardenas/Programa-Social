using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Models;

namespace Proyecto.Modules.InscripcionDigital.Services;

/// <summary>
/// Motor de respuestas del asistente virtual.
/// Primera etapa: respuestas controladas por palabras clave + FAQ.
/// La clase está diseñada para sustituirse o extenderse con un proveedor de IA
/// sin cambiar el contrato de <c>Responder</c>.
/// </summary>
public static class ChatbotMotor
{
    // ── Interfaz pública ──────────────────────────────────────────────────────

    /// <summary>
    /// Genera una respuesta para el mensaje del ciudadano.
    /// <paramref name="ctx"/> es <c>null</c> cuando el ciudadano no ha iniciado sesión.
    /// </summary>
    public static string Responder(string mensaje, ChatbotContexto? ctx)
    {
        var msg = Normalizar(mensaje);

        // Respuestas personalizadas (solo si está autenticado)
        if (ctx is not null)
        {
            var respuestaPersonalizada = ResponderPersonalizado(msg, ctx);
            if (respuestaPersonalizada is not null) return respuestaPersonalizada;
        }

        // FAQ general
        return ResponderGeneral(msg, ctx is not null);
    }

    // ── Respuestas personalizadas ─────────────────────────────────────────────

    private static string? ResponderPersonalizado(string msg, ChatbotContexto ctx)
    {
        // Estado de solicitud
        if (Contiene(msg, "estado", "solicitud", "inscripción", "inscripcion", "trámite", "tramite"))
        {
            if (ctx.InscripcionPendiente is { } s)
            {
                var estadoTexto = s.Estado switch
                {
                    EstadoSolicitud.Presentada =>
                        "está presentada y en espera de revisión por el personal municipal.",
                    EstadoSolicitud.Observada =>
                        $"tiene observaciones pendientes. Motivo: {s.MotivoObservacion ?? "ver en Mis solicitudes"}. Puedes subsanarla desde el portal.",
                    EstadoSolicitud.EnSubsanacion =>
                        "está en proceso de subsanación. Cuando termines, confirma desde el portal.",
                    EstadoSolicitud.Subsanada =>
                        "fue subsanada y está en espera de nueva revisión municipal.",
                    _ => s.Estado.ToString()
                };
                return $"Tu solicitud de inscripción con seguimiento **{s.NumeroSeguimiento}** {estadoTexto}";
            }
            if (ctx.TotalInscripciones == 0)
                return "Todavía no tienes solicitudes de inscripción presentadas. Puedes iniciar una desde el menú principal.";
            return $"Tienes {ctx.TotalInscripciones} solicitud(es) registrada(s). Consulta el detalle en **Mis solicitudes**.";
        }

        // Revalidación
        if (Contiene(msg, "revalidación", "revalidacion", "renovar", "renovación"))
        {
            if (ctx.RevalidacionActiva is { } r)
            {
                var estadoTexto = r.Estado switch
                {
                    EstadoSolicitud.Presentada => "está presentada y en espera de revisión.",
                    EstadoSolicitud.Observada =>
                        $"tiene observaciones: {r.MotivoObservacion ?? "ver en Mis solicitudes"}.",
                    EstadoSolicitud.Subsanada => "fue subsanada y está pendiente de revisión.",
                    _ => r.Estado.ToString()
                };
                return $"Tu solicitud de revalidación con seguimiento **{r.NumeroSeguimiento}** {estadoTexto}";
            }
            if (ctx.TotalRevalidaciones == 0)
                return "No tienes solicitudes de revalidación activas. Si tu beneficio está próximo a vencer, ingresa a **Revalidación** desde el menú.";
            return "Tienes solicitudes de revalidación. Revisa el detalle en **Mis solicitudes**.";
        }

        // Notificaciones
        if (Contiene(msg, "notificación", "notificacion", "notificaciones", "aviso", "mensaje"))
        {
            return ctx.NotificacionesNoLeidas switch
            {
                0 => "No tienes notificaciones pendientes. Cuando haya novedades sobre tus trámites, aparecerán aquí.",
                1 => "Tienes **1 notificación sin leer**. Puedes verla en el ícono de campana del portal.",
                _ => $"Tienes **{ctx.NotificacionesNoLeidas} notificaciones sin leer**. Accede al ícono de campana para revisarlas."
            };
        }

        // Observación
        if (Contiene(msg, "observación", "observacion", "subsanar", "subsanación", "corregir"))
        {
            if (ctx.InscripcionPendiente is { Estado: EstadoSolicitud.Observada } obs)
                return $"Tu solicitud **{obs.NumeroSeguimiento}** tiene observaciones. Ve a **Mis solicitudes**, selecciona esa solicitud y pulsa **Subsanar** para adjuntar los documentos corregidos.";
            if (ctx.InscripcionPendiente is not null)
                return "Tu solicitud no tiene observaciones pendientes en este momento.";
        }

        return null;
    }

    // ── FAQ general ───────────────────────────────────────────────────────────

    private static string ResponderGeneral(string msg, bool autenticado)
    {
        // Inscripción
        if (Contiene(msg, "inscrib", "inscripción", "inscripcion", "registrar", "registro", "nuevo"))
            return "Para inscribirte como beneficiario:\n1. Ingresa tu DNI en la página de inicio del portal.\n2. Verifica tu identidad con el código OTP.\n3. Selecciona **Nueva inscripción** en el menú.\n4. Completa el formulario con tus datos y adjunta los documentos requeridos.\n5. Presenta tu solicitud y guarda el número de seguimiento.\n\nEl personal municipal revisará tu solicitud.";

        if (Contiene(msg, "requisito", "documento", "necesito", "pedir", "adjuntar"))
            return "Los documentos habituales son:\n• Copia del DNI vigente.\n• Constancia de domicilio (recibo de agua, luz o carta notarial).\n• Otros documentos que el personal municipal pueda solicitar según el caso.\n\nEl sistema te indicará exactamente qué documentos adjuntar durante el proceso.";

        if (Contiene(msg, "seguimiento", "consultar", "estado", "cómo sé", "como se", "verificar"))
        {
            if (autenticado)
                return "Puedes consultar el estado de tus trámites en **Mis solicitudes** del menú principal. También puedes buscar por número de seguimiento desde la página de inicio del portal.";
            return "Para consultar el estado de tu solicitud:\n1. Ingresa al portal con tu DNI y código OTP.\n2. Ve a **Mis solicitudes**.\n3. También puedes usar el número de seguimiento en la opción **Consultar trámite**.";
        }

        if (Contiene(msg, "observ", "subsanar", "subsanación", "subsanacion", "corregir", "error"))
            return "Si tu solicitud tiene observaciones:\n1. Ingresa al portal con tu DNI y OTP.\n2. Ve a **Mis solicitudes** y busca la solicitud observada.\n3. Haz clic en **Subsanar**.\n4. Lee el motivo de observación, corrige los documentos y adjúntalos.\n5. Confirma la subsanación.\n\nTu solicitud volverá a revisión del personal municipal.";

        if (Contiene(msg, "revalid", "renovar", "renovación", "renovacion", "vigencia"))
            return "La revalidación permite actualizar tu información para mantener tu beneficio activo.\n1. Ingresa al portal con tu DNI y OTP.\n2. Selecciona **Revalidación** en el menú.\n3. Confirma tus datos y adjunta la documentación solicitada.\n4. Presenta la solicitud y guarda el número de seguimiento.\n\nEl personal municipal procesará tu solicitud.";

        if (Contiene(msg, "aprobad", "aprobó", "aprob"))
            return "Cuando tu solicitud sea aprobada recibirás una notificación en el portal. También puedes verificar el estado en **Mis solicitudes**. Las aprobaciones son procesadas por el personal municipal de la Municipalidad Provincial de Huamanga.";

        if (Contiene(msg, "rechazad", "rechaz"))
            return "Si tu solicitud fue rechazada, en el detalle de la misma encontrarás el motivo indicado por el personal municipal. Si crees que hay un error, acércate a las oficinas de la Municipalidad para recibir orientación personalizada.";

        if (Contiene(msg, "notificaci", "avis", "campana"))
            return "Las notificaciones aparecen en el ícono de campana del portal. Te informan sobre cambios en el estado de tus solicitudes: presentación, observaciones, aprobaciones y rechazos.";

        if (Contiene(msg, "otp", "código", "codigo", "contraseña", "contrasena", "clave"))
            return "El código OTP es un número de 6 dígitos que se genera al ingresar tu DNI. Llega a tu teléfono y solo es válido por unos minutos. No compartas ese código con nadie. La Municipalidad nunca te solicitará tu código OTP por teléfono.";

        if (Contiene(msg, "atención", "atencion", "oficina", "municipalidad", "presencial", "contacto", "teléfono", "telefono", "dirección", "direccion"))
            return "Para atención presencial puedes acudir a las oficinas de la Subgerencia de Programas Sociales de la Municipalidad Provincial de Huamanga, ubicada en Ayacucho. Consulta el horario de atención vigente directamente con la institución.";

        if (Contiene(msg, "hola", "buenas", "buen día", "buen dia", "buenos días", "buenos dias", "saludos"))
            return "¡Hola! Soy el asistente virtual del Portal de Programas Sociales de la Municipalidad Provincial de Huamanga. Puedo ayudarte con inscripciones, revalidaciones, seguimiento de trámites y más. ¿En qué te puedo ayudar?";

        if (Contiene(msg, "gracias", "muchas gracias", "ok", "entendido", "listo"))
            return "De nada. Recuerda que puedes consultarme en cualquier momento desde el portal. ¡Que tengas un buen día!";

        // Respuesta por defecto
        return "No tengo información suficiente sobre eso. Te recomiendo:\n• Revisar **Mis solicitudes** para el estado de tus trámites.\n• Consultar la sección de **Ayuda** del portal.\n• Acudir a las oficinas de la Municipalidad Provincial de Huamanga para atención personalizada.\n\n¿Hay algo más en lo que pueda orientarte?";
    }

    // ── Utilidades ────────────────────────────────────────────────────────────

    private static bool Contiene(string msg, params string[] palabras) =>
        palabras.Any(p => msg.Contains(p, StringComparison.OrdinalIgnoreCase));

    private static string Normalizar(string texto) =>
        texto.Normalize(System.Text.NormalizationForm.FormD)
             .ToLowerInvariant()
             .Trim();
}
