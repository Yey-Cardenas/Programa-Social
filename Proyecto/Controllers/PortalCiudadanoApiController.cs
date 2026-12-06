using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Interfaces;
using Proyecto.Modules.InscripcionDigital.Models;
using Proyecto.Modules.InscripcionDigital.Services;

namespace Proyecto.Controllers;

/// <summary>
/// API interna del Portal del Ciudadano.
/// Todos los endpoints verifican la sesión ciudadana por cookie.
/// No requieren Identity — el ciudadano se identifica por DNI + OTP.
/// </summary>
[ApiController]
[Route("api/portal")]
public sealed class PortalCiudadanoApiController(
    AppDbContext context,
    SesionCiudadanaService sesionService,
    INotificacionCiudadanoService notificacionService,
    ISolicitudInscripcionService inscripcionService,
    ISolicitudRevalidacionService revalidacionService) : ControllerBase
{
    private const string CookieToken = "sesion_ciudadana";

    // ── Notificaciones ────────────────────────────────────────────────────────

    [HttpGet("notificaciones")]
    public async Task<IActionResult> GetNotificaciones(CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return Unauthorized("Sesión ciudadana no válida.");
        var lista = await notificacionService.ListarPorDniAsync(sesion.Dni, ct);
        return Ok(lista.Select(n => new
        {
            n.Id, n.Titulo, n.Mensaje, n.Tipo,
            n.SolicitudTipo, n.NumeroSeguimiento, n.Leida,
            FechaCreacion = n.FechaCreacionUtc
        }));
    }

    [HttpGet("notificaciones/conteo")]
    public async Task<IActionResult> GetConteo(CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return Ok(new { conteo = 0 });
        var conteo = await notificacionService.ContarNoLeidasAsync(sesion.Dni, ct);
        return Ok(new { conteo });
    }

    [HttpPost("notificaciones/{id:int}/leer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarLeida(int id, CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return Unauthorized();
        var ok = await notificacionService.MarcarLeidaAsync(id, sesion.Dni, ct);
        return ok ? Ok() : NotFound();
    }

    [HttpPost("notificaciones/leer-todas")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarTodasLeidas(CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return Unauthorized();
        var total = await notificacionService.MarcarTodasLeidasAsync(sesion.Dni, ct);
        return Ok(new { marcadas = total });
    }

    // ── Chatbot ───────────────────────────────────────────────────────────────

    [HttpPost("chatbot/mensaje")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChatbotMensaje(
        [FromBody] ChatbotMensajeRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request?.Mensaje))
            return BadRequest("El mensaje no puede estar vacío.");

        var sesion = await ObtenerSesionActivaAsync(ct);
        string? dni = sesion?.Dni;

        ChatbotContexto? ctx = null;
        if (dni is not null)
        {
            var inscripciones = await inscripcionService.ListarPorDniAsync(dni, ct);
            var revalidaciones = await revalidacionService.ListarPorDniAsync(dni, ct);
            var noLeidas = await notificacionService.ContarNoLeidasAsync(dni, ct);
            ctx = new ChatbotContexto(
                Dni: dni,
                TotalInscripciones: inscripciones.Count,
                InscripcionesActivas: inscripciones.Count(s =>
                    s.Estado is EstadoSolicitud.Presentada or EstadoSolicitud.Observada
                        or EstadoSolicitud.EnSubsanacion or EstadoSolicitud.Subsanada),
                InscripcionPendiente: inscripciones
                    .OrderByDescending(s => s.FechaPresentacion)
                    .FirstOrDefault(s => s.Estado is EstadoSolicitud.Presentada
                        or EstadoSolicitud.Observada or EstadoSolicitud.EnSubsanacion
                        or EstadoSolicitud.Subsanada),
                TotalRevalidaciones: revalidaciones.Count,
                RevalidacionActiva: revalidaciones
                    .OrderByDescending(s => s.FechaPresentacion)
                    .FirstOrDefault(s => s.Estado is EstadoSolicitud.Presentada
                        or EstadoSolicitud.Observada or EstadoSolicitud.EnSubsanacion
                        or EstadoSolicitud.Subsanada),
                NotificacionesNoLeidas: noLeidas);
        }

        var respuesta = ChatbotMotor.Responder(request.Mensaje.Trim(), ctx);
        return Ok(new { respuesta, autenticado = dni is not null });
    }

    // ── Helper ────────────────────────────────────────────────────────────────

    private async Task<SesionCiudadana?> ObtenerSesionActivaAsync(CancellationToken ct)
    {
        if (!Request.Cookies.TryGetValue(CookieToken, out var tokenStr)
            || !Guid.TryParse(tokenStr, out var token))
            return null;
        return await sesionService.ObtenerSesionActivaAsync(token, ct);
    }
}

public sealed record ChatbotMensajeRequest(string Mensaje);
