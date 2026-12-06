using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Interfaces;
using Proyecto.Modules.InscripcionDigital.Models;
using System.Security.Claims;

namespace Proyecto.Controllers;

[Authorize(Roles = IdentityRoles.DirigenteComite + "," + IdentityRoles.PersonalSubGerencia)]
public sealed class SolicitudesController(
    AppDbContext context,
    ISolicitudInscripcionService inscripcionService,
    ISolicitudRevalidacionService revalidacionService,
    IDocumentoService documentoService) : Controller
{
    private static readonly EstadoSolicitud[] EstadosActivos =
        [EstadoSolicitud.Presentada, EstadoSolicitud.Observada,
         EstadoSolicitud.EnSubsanacion, EstadoSolicitud.Subsanada];

    [HttpGet]
    public async Task<IActionResult> Index(
        string? tipo, string? estado, string? dni,
        CancellationToken ct)
    {
        var comiteId = ObtenerComiteId();
        var esPersonal = User.IsInRole(IdentityRoles.PersonalSubGerencia);
        var filtro = esPersonal ? null : comiteId;

        EstadoSolicitud? estadoFiltro = null;
        if (!string.IsNullOrWhiteSpace(estado)
            && Enum.TryParse<EstadoSolicitud>(estado, out var est))
            estadoFiltro = est;

        IEnumerable<SolicitudInscripcion> inscripciones = [];
        IEnumerable<SolicitudRevalidacion> revalidaciones = [];

        if (tipo != "revalidacion")
            inscripciones = await inscripcionService.ListarActivasAsync(filtro, estadoFiltro, dni, ct);
        if (tipo != "inscripcion")
            revalidaciones = await revalidacionService.ListarActivasAsync(filtro, estadoFiltro, dni, ct);

        var vm = new BandejaSolicitudesViewModel
        {
            FiltroTipo = tipo ?? "todas",
            FiltroEstado = estado ?? string.Empty,
            FiltroDni = dni ?? string.Empty,
            Inscripciones = inscripciones.Select(s => new RevisionSolicitudViewModel
            {
                Id = s.Id,
                TipoTramite = "Inscripción",
                Dni = MascararDni(s.Dni),
                NombreSolicitante = $"{s.Nombres} {s.Apellidos}",
                NumeroSeguimiento = s.NumeroSeguimiento,
                Estado = s.Estado.ToString(),
                FechaPresentacion = s.FechaPresentacion,
                ComiteNombre = s.Comite?.Nombre,
                OtpVerificado = s.OtpVerificado
            }).ToList(),
            Revalidaciones = revalidaciones.Select(s => new RevisionSolicitudViewModel
            {
                Id = s.Id,
                TipoTramite = "Revalidación",
                Dni = MascararDni(s.Dni),
                NombreSolicitante = s.Beneficiario is not null
                    ? $"{s.Beneficiario.Nombres} {s.Beneficiario.Apellidos}"
                    : s.Dni,
                NumeroSeguimiento = s.NumeroSeguimiento,
                Estado = s.Estado.ToString(),
                FechaPresentacion = s.FechaPresentacion,
                ComiteNombre = s.Beneficiario?.Comite?.Nombre,
                OtpVerificado = s.OtpVerificado
            }).ToList()
        };

        return View(vm);
    }

    // ── Marcado de documentos ─────────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AceptarDocumento(int id, CancellationToken ct)
    {
        var uid = UserId();
        if (uid is null) return Challenge();
        var ok = await documentoService.CambiarEstadoAsync(
            id, EstadoDocumento.Aceptado, uid, ct);
        TempData[ok ? "Mensaje" : "Error"] = ok
            ? "Documento marcado como aceptado."
            : "El documento no está disponible para evaluación.";
        return Redirect(VolverDetalle());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RechazarDocumento(int id, CancellationToken ct)
    {
        var uid = UserId();
        if (uid is null) return Challenge();
        var ok = await documentoService.CambiarEstadoAsync(
            id, EstadoDocumento.Rechazado, uid, ct);
        TempData[ok ? "Mensaje" : "Error"] = ok
            ? "Documento marcado como rechazado. El ciudadano deberá reemplazarlo."
            : "El documento no está disponible para evaluación.";
        return Redirect(VolverDetalle());
    }

    private string VolverDetalle()
    {
        var referer = Request.Headers.Referer.ToString();
        return string.IsNullOrWhiteSpace(referer)
            ? "/Solicitudes"
            : referer;
    }

    [HttpGet("Solicitudes/Inscripcion/{id:int}")]
    public async Task<IActionResult> DetalleInscripcion(int id, CancellationToken ct)
    {
        var solicitud = await inscripcionService.ObtenerAsync(id, ct);
        if (solicitud is null || !PuedeVerInscripcion(solicitud)) return NotFound();
        var bitacora = await ObtenerBitacoraAsync(TipoSolicitudBitacora.Inscripcion, id, ct);
        ViewBag.Bitacora = bitacora;
        return View("DetalleInscripcion", solicitud);
    }

    [HttpGet("Solicitudes/Revalidacion/{id:int}")]
    public async Task<IActionResult> DetalleRevalidacion(int id, CancellationToken ct)
    {
        var solicitud = await revalidacionService.ObtenerAsync(id, ct);
        if (solicitud is null || !PuedeVerRevalidacion(solicitud)) return NotFound();
        var bitacora = await ObtenerBitacoraAsync(TipoSolicitudBitacora.Revalidacion, id, ct);
        ViewBag.Bitacora = bitacora;
        return View("DetalleRevalidacion", solicitud);
    }

    // ── Acciones sobre inscripción ───────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AprobarInscripcion(int id, CancellationToken ct)
    {
        var uid = UserId();
        if (uid is null) return Challenge();
        var resultado = await inscripcionService.AprobarAsync(
            id, uid, RemoteIp(), ct);
        TempData[resultado.Exito ? "Mensaje" : "Error"] =
            resultado.Exito ? "Solicitud aprobada. Se creó el beneficiario en el padrón." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ObservarInscripcion(int id, string motivo, CancellationToken ct)
    {
        var uid = UserId();
        if (uid is null) return Challenge();
        var resultado = await inscripcionService.ObservarAsync(id, motivo, uid, RemoteIp(), ct);
        TempData[resultado.Exito ? "Mensaje" : "Error"] =
            resultado.Exito ? "Solicitud observada." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RechazarInscripcion(int id, string motivo, CancellationToken ct)
    {
        var uid = UserId();
        if (uid is null) return Challenge();
        var resultado = await inscripcionService.RechazarAsync(id, motivo, uid, RemoteIp(), ct);
        TempData[resultado.Exito ? "Mensaje" : "Error"] =
            resultado.Exito ? "Solicitud rechazada." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    // ── Acciones sobre revalidación ──────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AprobarRevalidacion(int id, CancellationToken ct)
    {
        var uid = UserId();
        if (uid is null) return Challenge();
        var resultado = await revalidacionService.AprobarAsync(id, uid, RemoteIp(), ct);
        TempData[resultado.Exito ? "Mensaje" : "Error"] =
            resultado.Exito ? "Revalidación aprobada en el padrón." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ObservarRevalidacion(int id, string motivo, CancellationToken ct)
    {
        var uid = UserId();
        if (uid is null) return Challenge();
        var resultado = await revalidacionService.ObservarAsync(id, motivo, uid, RemoteIp(), ct);
        TempData[resultado.Exito ? "Mensaje" : "Error"] =
            resultado.Exito ? "Solicitud observada." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RechazarRevalidacion(int id, string motivo, CancellationToken ct)
    {
        var uid = UserId();
        if (uid is null) return Challenge();
        var resultado = await revalidacionService.RechazarAsync(id, motivo, uid, RemoteIp(), ct);
        TempData[resultado.Exito ? "Mensaje" : "Error"] =
            resultado.Exito ? "Solicitud rechazada." : resultado.Error;
        return RedirectToAction(nameof(Index));
    }

    // ── Descarga de documentos ───────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> DescargarDocumento(int id, CancellationToken ct)
    {
        // Verificar que el documento pertenece a una solicitud accesible
        var doc = await context.DocumentosAdjuntos
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, ct);
        if (doc is null) return NotFound();

        var esPersonal = User.IsInRole(IdentityRoles.PersonalSubGerencia);
        var comiteId = ObtenerComiteId();

        if (!esPersonal && comiteId.HasValue)
        {
            // Verificar alcance de comité
            if (doc.SolicitudInscripcionId.HasValue)
            {
                var sol = await context.SolicitudesInscripcion
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == doc.SolicitudInscripcionId, ct);
                if (sol?.ComiteId != comiteId) return NotFound();
            }
            else if (doc.SolicitudRevalidacionId.HasValue)
            {
                var sol = await context.SolicitudesRevalidacion
                    .AsNoTracking()
                    .Include(s => s.Beneficiario)
                    .FirstOrDefaultAsync(s => s.Id == doc.SolicitudRevalidacionId, ct);
                if (sol?.Beneficiario?.ComiteId != comiteId) return NotFound();
            }
        }

        var archivo = await documentoService.ObtenerAsync(id, ct);
        if (archivo is null) return NotFound();
        var (stream, mime, nombre) = archivo.Value;
        return File(stream, mime, nombre);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private string? UserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private string? RemoteIp() => HttpContext.Connection.RemoteIpAddress?.ToString();

    private int? ObtenerComiteId()
    {
        if (User.IsInRole(IdentityRoles.PersonalSubGerencia)) return null;
        var claim = User.FindFirstValue(IdentityClaimTypes.ComiteId);
        return int.TryParse(claim,
            System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,
            out var id) ? id : null;
    }

    private bool PuedeVerInscripcion(SolicitudInscripcion s)
    {
        if (User.IsInRole(IdentityRoles.PersonalSubGerencia)) return true;
        var cid = ObtenerComiteId();
        return cid is null || s.ComiteId == cid;
    }

    private bool PuedeVerRevalidacion(SolicitudRevalidacion s)
    {
        if (User.IsInRole(IdentityRoles.PersonalSubGerencia)) return true;
        var cid = ObtenerComiteId();
        return cid is null || s.Beneficiario?.ComiteId == cid;
    }

    private Task<List<BitacoraInscripcionDigital>> ObtenerBitacoraAsync(
        TipoSolicitudBitacora tipo, int id, CancellationToken ct) =>
        context.BitacoraInscripcion
            .AsNoTracking()
            .Where(b => b.TipoSolicitud == tipo && b.SolicitudId == id)
            .OrderBy(b => b.FechaUtc)
            .ToListAsync(ct);

    private static string MascararDni(string dni) =>
        dni.Length == 8 ? $"****{dni[4..]}" : "********";
}
