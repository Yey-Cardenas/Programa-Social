namespace Proyecto.Modules.InscripcionDigital.Models;

/// <summary>
/// Contexto opcional del chatbot cuando el ciudadano está autenticado.
/// Solo contiene datos de lectura — el chatbot nunca escribe en el sistema.
/// </summary>
public sealed record ChatbotContexto(
    string Dni,
    int TotalInscripciones,
    int InscripcionesActivas,
    Proyecto.Modules.InscripcionDigital.Entities.SolicitudInscripcion? InscripcionPendiente,
    int TotalRevalidaciones,
    Proyecto.Modules.InscripcionDigital.Entities.SolicitudRevalidacion? RevalidacionActiva,
    int NotificacionesNoLeidas);
