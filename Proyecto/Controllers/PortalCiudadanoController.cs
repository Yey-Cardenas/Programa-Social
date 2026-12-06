using Microsoft.AspNetCore.Mvc;

namespace Proyecto.Controllers;

/// <summary>
/// Página de entrada del Portal Ciudadano.
/// Presenta los servicios disponibles y redirige al flujo DNI+OTP existente.
/// No usa Identity ni crea cuentas de usuario.
/// </summary>
public sealed class PortalCiudadanoController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        // Si hay una sesión ciudadana activa (cookie), ir directo al menú del portal
        if (Request.Cookies.ContainsKey("sesion_ciudadana"))
            return RedirectToAction("Menu", "Inscripcion");

        return View();
    }
}
