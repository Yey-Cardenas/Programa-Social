using Microsoft.AspNetCore.Mvc;

namespace Proyecto.Controllers;

/// <summary>
/// Página de entrada del Portal de Trabajadores Municipales.
/// Solo presenta la landing y redirige al login Identity existente.
/// Toda la autenticación y autorización real la maneja AccountController + Identity.
/// </summary>
public sealed class PortalTrabajadoresController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        // Si ya está autenticado con Identity, ir al panel administrativo
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View();
    }
}
