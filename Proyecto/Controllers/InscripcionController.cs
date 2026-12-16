using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Proyecto.Data;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Interfaces;
using Proyecto.Modules.InscripcionDigital.Models;
using Proyecto.Modules.InscripcionDigital.Services;

namespace Proyecto.Controllers;

/// <summary>Portal público para ciudadanos — no requiere Identity.</summary>
public sealed class InscripcionController(
    AppDbContext context,
    SesionCiudadanaService sesionService,
    ISolicitudInscripcionService inscripcionService,
    ISolicitudRevalidacionService revalidacionService,
    IWebHostEnvironment env) : Controller
{
    private const string CookieToken = "sesion_ciudadana";

    // ── Entrada ──────────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Index()
    {
        // Si el usuario ya está autenticado con Identity (personal municipal),
        // redirigirlo al panel administrativo, no al portal ciudadano.
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewBag.EsDesarrollo = env.IsDevelopment();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IngresarDni(string dni, string? telefono, CancellationToken ct)
    {
        ViewBag.EsDesarrollo = env.IsDevelopment();
        // Anti-enumeración: respuesta uniforme sin revelar si el DNI existe.
        if (string.IsNullOrWhiteSpace(dni) || dni.Length != 8 || !dni.All(char.IsAsciiDigit))
        {
            ViewBag.Error = "Ingrese un DNI válido de 8 dígitos.";
            return View("Index");
        }

        if (string.IsNullOrWhiteSpace(telefono) ||
            telefono.Length != 9 ||
            !telefono.All(char.IsAsciiDigit))
        {
            ViewBag.Error = "Ingrese un celular peruano válido de 9 dígitos.";
            return View("Index");
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var ua = Request.Headers.UserAgent.ToString();

        (Guid Token, string Codigo) resultadoOtp;

        try
        {
            resultadoOtp = await sesionService.CrearSesionConCodigoAsync(
                dni, ip ?? "", ua, ct, telefono);
        }
        catch (InvalidOperationException)
        {
            ViewBag.Error = "No fue posible enviar el código de verificación. Verifique el celular e inténtelo nuevamente.";
            return View("Index");
        }

        var (token, codigo) = resultadoOtp;

        // SEGURIDAD: el código OTP solo se muestra en pantalla en entorno de desarrollo.
        // En producción el código llega por INotificador (SMS/WhatsApp) y nunca se expone en la vista.
        if (env.IsDevelopment())
        {
            TempData["OtpDevMode"] = codigo;
            TempData["OtpInfo"] = "Código OTP generado. En producción se enviaría por SMS/WhatsApp.";
        }

        Response.Cookies.Append(CookieToken, token.ToString(), new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            // En producción (Azure App Service) siempre Secure=true aunque la
            // petición interna llegue como HTTP (el SSL termina en el load balancer).
            Secure = !env.IsDevelopment(),
            Expires = DateTimeOffset.UtcNow.AddHours(1)
        });

        return RedirectToAction(nameof(VerificarOtp));
    }

    [HttpGet]
    public IActionResult VerificarOtp() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerificarOtp(string codigo, CancellationToken ct)
    {
        if (!Request.Cookies.TryGetValue(CookieToken, out var tokenStr)
            || !Guid.TryParse(tokenStr, out var token))
            return RedirectToAction(nameof(Index));

        var resultado = await sesionService.VerificarOtpAsync(token, codigo, ct);

        return resultado switch
        {
            ResultadoVerificacion.Correcto  => RedirectToAction(nameof(Menu)),
            ResultadoVerificacion.Vencido   => VolverConError(nameof(VerificarOtp),
                "El código expiró. Por favor vuelva a ingresar su DNI."),
            ResultadoVerificacion.Bloqueado => VolverConError(nameof(VerificarOtp),
                "Sesión bloqueada por demasiados intentos. Vuelva a ingresar su DNI."),
            _ => VolverConError(nameof(VerificarOtp), "Código incorrecto. Intente nuevamente.")
        };
    }

    [HttpGet]
    public async Task<IActionResult> Menu(CancellationToken ct)
    {
        // Personal municipal autenticado con Identity nunca entra al panel ciudadano.
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        var notifService = HttpContext.RequestServices
            .GetRequiredService<INotificacionCiudadanoService>();

        // Datos para el panel principal
        var inscripciones = await inscripcionService.ListarPorDniAsync(sesion.Dni, ct);
        var revalidaciones = await revalidacionService.ListarPorDniAsync(sesion.Dni, ct);
        var ultimasNotif = await notifService.UltimasAsync(sesion.Dni, 3, ct);
        var noLeidas = await notifService.ContarNoLeidasAsync(sesion.Dni, ct);

        ViewBag.Dni = sesion.Dni;
        ViewBag.TotalInscripciones = inscripciones.Count;
        ViewBag.InscripcionesActivas = inscripciones.Count(s =>
            s.Estado is EstadoSolicitud.Presentada or EstadoSolicitud.Observada
                or EstadoSolicitud.EnSubsanacion or EstadoSolicitud.Subsanada);
        ViewBag.TotalRevalidaciones = revalidaciones.Count;
        ViewBag.RevalidacionesActivas = revalidaciones.Count(s =>
            s.Estado is EstadoSolicitud.Presentada or EstadoSolicitud.Observada
                or EstadoSolicitud.EnSubsanacion or EstadoSolicitud.Subsanada);
        ViewBag.UltimasNotificaciones = ultimasNotif;
        ViewBag.NotificacionesNoLeidas = noLeidas;
        ViewBag.TienePendientes = inscripciones.Any(s =>
            s.Estado is EstadoSolicitud.Observada) ||
            revalidaciones.Any(s => s.Estado is EstadoSolicitud.Observada);

        // ── Reglas de acceso a trámites ────────────────────────────────────
        // Inscripción bloqueada si ya hay aprobada o solicitud en proceso
        var tieneInscripcionAprobada = inscripciones.Any(s => s.Estado == EstadoSolicitud.Aprobada);
        var tieneInscripcionEnProceso = inscripciones.Any(s =>
            s.Estado is EstadoSolicitud.Presentada or EstadoSolicitud.Observada
                or EstadoSolicitud.EnSubsanacion or EstadoSolicitud.Subsanada);
        ViewBag.PuedeNuevaInscripcion = !tieneInscripcionAprobada && !tieneInscripcionEnProceso;
        ViewBag.MotivoBloqueoInscripcion = tieneInscripcionAprobada
            ? "Ya tienes una inscripción aprobada."
            : tieneInscripcionEnProceso
                ? "Ya tienes una solicitud de inscripción en proceso."
                : null;

        // Revalidación habilitada solo si existe notificación de tipo RevalidacionPendiente no leída
        // o si hay una solicitud de revalidación activa que el ciudadano debe continuar
        var tieneNotifRevalidacion = await context.NotificacionesCiudadano
            .AsNoTracking()
            .AnyAsync(n => n.Dni == sesion.Dni
                && n.Tipo == TipoNotificacionCiudadano.RevalidacionPendiente
                && !n.Leida, ct);
        var tieneRevalidacionEnProceso = revalidaciones.Any(s =>
            s.Estado is EstadoSolicitud.Presentada or EstadoSolicitud.Observada
                or EstadoSolicitud.EnSubsanacion or EstadoSolicitud.Subsanada);
        ViewBag.PuedeRevalidar = tieneNotifRevalidacion || tieneRevalidacionEnProceso;
        ViewBag.MotivoBloqueoRevalidacion = (!tieneNotifRevalidacion && !tieneRevalidacionEnProceso)
            ? "La revalidación se habilitará cuando recibas una notificación oficial al respecto."
            : null;

        ViewBag.EsDesarrollo = env.IsDevelopment();
        return View();
    }

    // ── Nueva inscripción ────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> NuevaInscripcion(CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        // Backend: impedir nueva inscripción si ya hay aprobada o en proceso
        var bloqueo = await EvaluarBloqueoInscripcionAsync(sesion.Dni, ct);
        if (bloqueo is not null)
        {
            TempData["Error"] = bloqueo;
            return RedirectToAction(nameof(Menu));
        }

        await CargarListasAsync(ct);
        return View(new NuevaInscripcionViewModel { Dni = sesion.Dni });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NuevaInscripcion(
        NuevaInscripcionViewModel modelo,
        IFormFileCollection archivos,
        CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        // Backend: revalidar bloqueo en el POST también
        var bloqueo = await EvaluarBloqueoInscripcionAsync(sesion.Dni, ct);
        if (bloqueo is not null)
        {
            TempData["Error"] = bloqueo;
            return RedirectToAction(nameof(Menu));
        }

        modelo.Dni = sesion.Dni;
        ModelState.Remove(nameof(modelo.Dni));
        if (modelo.ComiteId is null || modelo.ComiteId <= 0 ||
            !await context.Comites.AnyAsync(
                c => c.Id == modelo.ComiteId.Value && c.Activo, ct))
        {
            ModelState.AddModelError(
                nameof(modelo.ComiteId),
                "Seleccione un comité válido y activo.");
        }

        if (modelo.ProgramaId is null || modelo.ProgramaId <= 0 ||
            !await context.Programas.AnyAsync(
                p => p.Id == modelo.ProgramaId.Value, ct))
        {
            ModelState.AddModelError(
                nameof(modelo.ProgramaId),
                "Seleccione un programa válido.");
        }

        if (!ModelState.IsValid)
        {
            await CargarListasAsync(ct);
            return View(modelo);
        }

        // Validación rápida de tamaño en el controller (mejora la UX antes de guardar).
        // La validación completa de tipo y límite la hace DocumentoService.
        const long MaxBytes = 5L * 1024 * 1024;
        var archivosGrandes = archivos.Where(f => f.Length > MaxBytes).Select(f => f.FileName).ToList();
        if (archivosGrandes.Count > 0)
        {
            ModelState.AddModelError(string.Empty,
                $"El archivo '{archivosGrandes[0]}' supera el límite de 5 MB.");
            await CargarListasAsync(ct);
            return View(modelo);
        }



        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var dto = new PresentarInscripcionDto(
            sesion.Dni, modelo.Nombres, modelo.Apellidos,
            modelo.FechaNacimiento, modelo.Telefono, modelo.Direccion,
            modelo.ComiteId, modelo.ProgramaId,
            OtpVerificado: sesion.Verificada,
            SesionToken: sesion.Token);

        var resultado = await inscripcionService.PresentarAsync(dto, ct);

        if (!resultado.Exito && resultado.NumeroSeguimiento is not null)
            return RedirectToAction(nameof(Seguimiento),
                new { numero = resultado.NumeroSeguimiento });

        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error ?? "Error al presentar la solicitud.");
            await CargarListasAsync(ct);
            return View(modelo);
        }

        // Guardar documentos adjuntos
        var documentoService = HttpContext.RequestServices
            .GetRequiredService<IDocumentoService>();

        var solicitud = await inscripcionService.ObtenerPorSeguimientoAsync(
            resultado.NumeroSeguimiento!, ct);

        foreach (var archivo in archivos.Where(f => f.Length > 0))
        {
            try
            {
                await using var stream = archivo.OpenReadStream();
                await documentoService.GuardarAsync(
                    stream, archivo.FileName, archivo.Length,
                    "Documento", solicitud!.Id, null, ip, ct);
            }
            catch (InvalidOperationException ex)
            {
                TempData["AdvertenciaArchivo"] = ex.Message;
            }
        }

        TempData["Mensaje"] = $"Solicitud presentada. Su número de seguimiento es: {resultado.NumeroSeguimiento}";
        return RedirectToAction(nameof(Seguimiento),
            new { numero = resultado.NumeroSeguimiento });
    }

    // ── Revalidación ─────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Revalidacion(CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        // Backend: solo con notificación oficial o solicitud en curso
        if (!await PuedeRevalidarAsync(sesion.Dni, ct))
        {
            TempData["Error"] =
                "La revalidación se habilitará cuando recibas una notificación oficial al respecto.";
            return RedirectToAction(nameof(Menu));
        }

        var beneficiario = await context.Beneficiarios
            .AsNoTracking()
            .Include(b => b.Comite)
            .FirstOrDefaultAsync(b => b.Dni == sesion.Dni && b.Activo, ct);

        if (beneficiario is null)
        {
            TempData["Error"] = "No se encontró un beneficiario activo con su DNI.";
            return RedirectToAction(nameof(Menu));
        }

        return View(new RevalidacionDigitalViewModel
        {
            Dni = sesion.Dni,
            NombresBeneficiario = $"{beneficiario.Nombres} {beneficiario.Apellidos}",
            ComiteNombre = beneficiario.Comite?.Nombre ?? "(sin comité)",
            BeneficiarioId = beneficiario.Id
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revalidacion(
        RevalidacionDigitalViewModel modelo,
        IFormFileCollection archivos,
        CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        // Backend: revalidar permiso de revalidación en el POST
        if (!await PuedeRevalidarAsync(sesion.Dni, ct))
        {
            TempData["Error"] =
                "La revalidación se habilitará cuando recibas una notificación oficial al respecto.";
            return RedirectToAction(nameof(Menu));
        }

        if (!ModelState.IsValid) return View(modelo);

        // Validación rápida de tamaño en el controller.
        const long MaxBytes = 5L * 1024 * 1024;
        var archivosGrandes = archivos.Where(f => f.Length > MaxBytes).Select(f => f.FileName).ToList();
        if (archivosGrandes.Count > 0)
        {
            ModelState.AddModelError(string.Empty,
                $"El archivo '{archivosGrandes[0]}' supera el límite de 5 MB.");
            return View(modelo);
        }



        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var dto = new PresentarRevalidacionDto(
            modelo.BeneficiarioId, sesion.Dni,
            modelo.Telefono, modelo.DatosActualizados,
            OtpVerificado: sesion.Verificada,
            SesionToken: sesion.Token);

        var resultado = await revalidacionService.PresentarAsync(dto, ct);

        if (!resultado.Exito && resultado.NumeroSeguimiento is not null)
            return RedirectToAction(nameof(Seguimiento),
                new { numero = resultado.NumeroSeguimiento });

        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Error ?? "Error al presentar la solicitud.");
            return View(modelo);
        }

        var documentoService = HttpContext.RequestServices
            .GetRequiredService<IDocumentoService>();
        var solicitud = await revalidacionService.ObtenerPorSeguimientoAsync(
            resultado.NumeroSeguimiento!, ct);

        foreach (var archivo in archivos.Where(f => f.Length > 0))
        {
            try
            {
                await using var stream = archivo.OpenReadStream();
                await documentoService.GuardarAsync(
                    stream, archivo.FileName, archivo.Length,
                    "Documento", null, solicitud!.Id, ip, ct);
            }
            catch (InvalidOperationException ex)
            {
                TempData["AdvertenciaArchivo"] = ex.Message;
            }
        }

        TempData["Mensaje"] = $"Solicitud presentada. Su número de seguimiento es: {resultado.NumeroSeguimiento}";
        return RedirectToAction(nameof(Seguimiento),
            new { numero = resultado.NumeroSeguimiento });
    }

    // ── Seguimiento ──────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Seguimiento(string? numero, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(numero))
            return View("ConsultarSeguimiento");

        numero = numero.Trim();

        SeguimientoViewModel? vm = null;

        var insc = await inscripcionService.ObtenerPorSeguimientoAsync(numero, ct);
        if (insc is not null)
        {
            vm = new SeguimientoViewModel
            {
                NumeroSeguimiento = numero,
                TipoTramite = "Inscripción",
                Estado = insc.Estado.ToString(),
                FechaPresentacion = insc.FechaPresentacion,
                FechaResolucion = insc.FechaResolucion,
                MotivoObservacion = insc.MotivoObservacion,
                MotivoRechazo = insc.MotivoRechazo
            };
        }
        else
        {
            var rev = await revalidacionService.ObtenerPorSeguimientoAsync(numero, ct);
            if (rev is not null)
            {
                vm = new SeguimientoViewModel
                {
                    NumeroSeguimiento = numero,
                    TipoTramite = "Revalidación",
                    Estado = rev.Estado.ToString(),
                    FechaPresentacion = rev.FechaPresentacion,
                    FechaResolucion = rev.FechaResolucion,
                    MotivoObservacion = rev.MotivoObservacion,
                    MotivoRechazo = rev.MotivoRechazo
                };
            }
        }

        if (vm is null) return NotFound();
        return View(vm);
    }

    // ── Cierre de sesión ciudadana ───────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CerrarSesion(CancellationToken ct)
    {
        // Invalidar la sesión en base de datos antes de borrar la cookie.
        // Esto garantiza que un reintento con la cookie antigua no recupere la sesión.
        if (Request.Cookies.TryGetValue(CookieToken, out var tokenStr)
            && Guid.TryParse(tokenStr, out var token))
        {
            await sesionService.InvalidarSesionAsync(token, ct);
        }
        // Eliminar la cookie siempre, aunque el token no existiese.
        Response.Cookies.Delete(CookieToken);
        TempData["Mensaje"] = "Sesión cerrada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    // ── Mis notificaciones ────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> MisNotificaciones(CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        var notifService = HttpContext.RequestServices
            .GetRequiredService<INotificacionCiudadanoService>();
        var lista = await notifService.ListarPorDniAsync(sesion.Dni, ct);
        var noLeidas = await notifService.ContarNoLeidasAsync(sesion.Dni, ct);

        ViewBag.NotificacionesNoLeidas = noLeidas;
        return View(lista);
    }

    // ── Mis solicitudes ──────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> MisSolicitudes(CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        var inscripciones = await inscripcionService.ListarPorDniAsync(sesion.Dni, ct);
        var revalidaciones = await revalidacionService.ListarPorDniAsync(sesion.Dni, ct);

        var vm = new MisSolicitudesViewModel
        {
            Inscripciones = inscripciones.Select(MapResumen).ToList(),
            Revalidaciones = revalidaciones.Select(MapResumenReval).ToList()
        };
        return View(vm);
    }

    private static ResumenSolicitudViewModel MapResumen(SolicitudInscripcion s) => new()
    {
        Id = s.Id,
        Tipo = "Inscripción",
        NumeroSeguimiento = s.NumeroSeguimiento,
        Estado = s.Estado.ToString(),
        FechaPresentacion = s.FechaPresentacion,
        MotivoObservacion = s.MotivoObservacion,
        MotivoRechazo = s.MotivoRechazo
    };

    private static ResumenSolicitudViewModel MapResumenReval(SolicitudRevalidacion s) => new()
    {
        Id = s.Id,
        Tipo = "Revalidación",
        NumeroSeguimiento = s.NumeroSeguimiento,
        Estado = s.Estado.ToString(),
        FechaPresentacion = s.FechaPresentacion,
        MotivoObservacion = s.MotivoObservacion,
        MotivoRechazo = s.MotivoRechazo
    };

    // ── Subsanación de inscripción ────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> SubsanarInscripcion(int id, CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        var solicitud = await inscripcionService.ObtenerAsync(id, ct);
        if (solicitud is null || solicitud.Dni != sesion.Dni) return NotFound();
        if (solicitud.Estado != EstadoSolicitud.Observada)
            return RedirectToAction(nameof(MisSolicitudes));

        // Observada → EnSubsanacion
        await inscripcionService.IniciarSubsanacionAsync(id, sesion.Dni,
            HttpContext.Connection.RemoteIpAddress?.ToString(), ct);

        await context.Entry(solicitud).ReloadAsync(ct);
        return View("Subsanar", ConstruirSubsanacionVm(
            solicitud.Id, "Inscripción", solicitud.NumeroSeguimiento,
            solicitud.MotivoObservacion, solicitud.Documentos));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubsanarInscripcion(
        int id, IFormFileCollection archivos, CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        var solicitud = await inscripcionService.ObtenerAsync(id, ct);
        if (solicitud is null || solicitud.Dni != sesion.Dni) return NotFound();
        if (solicitud.Estado != EstadoSolicitud.EnSubsanacion)
            return RedirectToAction(nameof(MisSolicitudes));



        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var documentoService = HttpContext.RequestServices.GetRequiredService<IDocumentoService>();

        foreach (var archivo in archivos.Where(f => f.Length > 0))
        {
            try
            {
                await using var stream = archivo.OpenReadStream();
                await documentoService.GuardarAsync(
                    stream, archivo.FileName, archivo.Length,
                    "Subsanacion", solicitud.Id, null, ip, ct);
            }
            catch (InvalidOperationException ex)
            {
                TempData["AdvertenciaArchivo"] = ex.Message;
            }
        }

        await inscripcionService.CompletarSubsanacionAsync(id, sesion.Dni, ip, ct);

        TempData["Mensaje"] = "Subsanación completada. Su solicitud volvió a revisión.";
        return RedirectToAction(nameof(Seguimiento),
            new { numero = solicitud.NumeroSeguimiento });
    }

    // ── Subsanación de revalidación ───────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> SubsanarRevalidacion(int id, CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        var solicitud = await revalidacionService.ObtenerAsync(id, ct);
        if (solicitud is null || solicitud.Dni != sesion.Dni) return NotFound();
        if (solicitud.Estado != EstadoSolicitud.Observada)
            return RedirectToAction(nameof(MisSolicitudes));

        await revalidacionService.IniciarSubsanacionAsync(id, sesion.Dni,
            HttpContext.Connection.RemoteIpAddress?.ToString(), ct);

        await context.Entry(solicitud).ReloadAsync(ct);
        return View("Subsanar", ConstruirSubsanacionVm(
            solicitud.Id, "Revalidación", solicitud.NumeroSeguimiento,
            solicitud.MotivoObservacion, solicitud.Documentos));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubsanarRevalidacion(
        int id, IFormFileCollection archivos, CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        var solicitud = await revalidacionService.ObtenerAsync(id, ct);
        if (solicitud is null || solicitud.Dni != sesion.Dni) return NotFound();
        if (solicitud.Estado != EstadoSolicitud.EnSubsanacion)
            return RedirectToAction(nameof(MisSolicitudes));



        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var documentoService = HttpContext.RequestServices.GetRequiredService<IDocumentoService>();

        foreach (var archivo in archivos.Where(f => f.Length > 0))
        {
            try
            {
                await using var stream = archivo.OpenReadStream();
                await documentoService.GuardarAsync(
                    stream, archivo.FileName, archivo.Length,
                    "Subsanacion", null, solicitud.Id, ip, ct);
            }
            catch (InvalidOperationException ex)
            {
                TempData["AdvertenciaArchivo"] = ex.Message;
            }
        }

        await revalidacionService.CompletarSubsanacionAsync(id, sesion.Dni, ip, ct);

        TempData["Mensaje"] = "Subsanación completada. Su solicitud volvió a revisión.";
        return RedirectToAction(nameof(Seguimiento),
            new { numero = solicitud.NumeroSeguimiento });
    }

    // ── Descarga de documento del ciudadano (IDOR: solo sus propios documentos) ──

    [HttpGet]
    public async Task<IActionResult> DescargarDocumentoCiudadano(int id, CancellationToken ct)
    {
        var sesion = await ObtenerSesionActivaAsync(ct);
        if (sesion is null) return RedirectToAction(nameof(Index));

        var doc = await context.DocumentosAdjuntos
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, ct);
        if (doc is null) return NotFound();

        // Solo documentos de solicitudes que pertenecen al DNI de la sesión activa.
        if (doc.SolicitudInscripcionId.HasValue)
        {
            var pertenece = await context.SolicitudesInscripcion
                .AnyAsync(s => s.Id == doc.SolicitudInscripcionId && s.Dni == sesion.Dni, ct);
            if (!pertenece) return NotFound();
        }
        else if (doc.SolicitudRevalidacionId.HasValue)
        {
            var pertenece = await context.SolicitudesRevalidacion
                .AnyAsync(s => s.Id == doc.SolicitudRevalidacionId && s.Dni == sesion.Dni, ct);
            if (!pertenece) return NotFound();
        }
        else
        {
            return NotFound();
        }

        var documentoService = HttpContext.RequestServices.GetRequiredService<IDocumentoService>();
        var archivo = await documentoService.ObtenerAsync(id, ct);
        if (archivo is null) return NotFound();
        var (stream, mime, nombre) = archivo.Value;
        return File(stream, mime, nombre);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private SubsanacionViewModel ConstruirSubsanacionVm(
        int id, string tipo, string numero, string? motivo, IEnumerable<DocumentoAdjunto> documentos) =>
        new()
        {
            Id = id,
            Tipo = tipo,
            NumeroSeguimiento = numero,
            MotivoObservacion = motivo,
            Documentos = documentos.Select(d => new DocumentoResumenViewModel
            {
                Id = d.Id,
                NombreOriginal = d.NombreOriginal,
                Estado = d.Estado.ToString(),
                Rechazado = d.Estado == EstadoDocumento.Rechazado
            }).ToList()
        };

    private async Task<Modules.InscripcionDigital.Entities.SesionCiudadana?> ObtenerSesionActivaAsync(
        CancellationToken ct)
    {
        if (!Request.Cookies.TryGetValue(CookieToken, out var tokenStr)
            || !Guid.TryParse(tokenStr, out var token))
            return null;
        return await sesionService.ObtenerSesionActivaAsync(token, ct);
    }

    /// <summary>
    /// Evalúa si el ciudadano puede iniciar una nueva inscripción.
    /// Retorna el motivo de bloqueo o null si está permitido.
    /// Regla: una inscripción aprobada O una solicitud en proceso lo bloquean.
    /// </summary>
    private async Task<string?> EvaluarBloqueoInscripcionAsync(string dni, CancellationToken ct)
    {
        var inscripciones = await inscripcionService.ListarPorDniAsync(dni, ct);

        if (inscripciones.Any(s => s.Estado == EstadoSolicitud.Aprobada))
            return "Ya tienes una inscripción aprobada. No es necesario volver a inscribirte.";

        if (inscripciones.Any(s =>
            s.Estado is EstadoSolicitud.Presentada or EstadoSolicitud.Observada
                or EstadoSolicitud.EnSubsanacion or EstadoSolicitud.Subsanada))
            return "Ya tienes una solicitud de inscripción en proceso. Consulta su estado en Mis solicitudes.";

        return null;
    }

    /// <summary>
    /// Determina si el ciudadano puede iniciar/continuar una revalidación.
    /// Requisito: notificación oficial RevalidacionPendiente sin leer
    /// o una solicitud de revalidación en curso que deba continuar.
    /// </summary>
    private async Task<bool> PuedeRevalidarAsync(string dni, CancellationToken ct)
    {
        var tieneNotif = await context.NotificacionesCiudadano
            .AsNoTracking()
            .AnyAsync(n => n.Dni == dni
                && n.Tipo == TipoNotificacionCiudadano.RevalidacionPendiente
                && !n.Leida, ct);

        if (tieneNotif) return true;

        var revalidaciones = await revalidacionService.ListarPorDniAsync(dni, ct);
        return revalidaciones.Any(s =>
            s.Estado is EstadoSolicitud.Presentada or EstadoSolicitud.Observada
                or EstadoSolicitud.EnSubsanacion or EstadoSolicitud.Subsanada);
    }

    private async Task CargarListasAsync(CancellationToken ct)
    {
        ViewBag.Comites = await context.Comites
            .AsNoTracking()
            .Where(c => c.Activo)
            .OrderBy(c => c.Nombre)
            .Select(c => new SelectListItem(c.Nombre, c.Id.ToString()))
            .ToListAsync(ct);

        ViewBag.Programas = await context.Programas
            .AsNoTracking()
            .OrderBy(p => p.Nombre)
            .Select(p => new SelectListItem(p.Nombre, p.Id.ToString()))
            .ToListAsync(ct);
    }

    private IActionResult VolverConError(string vista, string mensaje)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction(vista);
    }
}
