using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto.Controllers;

[Authorize]
public sealed class OfflineController : Controller
{
    [HttpGet]
    public IActionResult Pendientes() => View();
}
