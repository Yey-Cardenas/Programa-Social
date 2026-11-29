using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Proyecto.Modules.Autenticacion.Entities;

namespace Proyecto.Controllers;

public sealed class AccountController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    ILogger<AccountController> logger) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        View(new LoginViewModel { ReturnUrl = returnUrl });

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied() => View();

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var identificador = modelo.Usuario.Trim();
        var usuario = await userManager.FindByNameAsync(identificador)
            ?? await userManager.FindByEmailAsync(identificador);
        if (usuario is null)
        {
            logger.LogWarning(
                "Inicio de sesión rechazado: no se encontró el usuario {Identificador}.",
                identificador);
            ModelState.AddModelError(string.Empty, "Usuario o contraseña incorrectos");
            return View(modelo);
        }

        if (!usuario.Activo)
        {
            logger.LogWarning(
                "Inicio de sesión rechazado: la cuenta {UserId} está desactivada.",
                usuario.Id);
            ModelState.AddModelError(string.Empty, "La cuenta está desactivada.");
            return View(modelo);
        }

        var resultado = await signInManager.PasswordSignInAsync(
            usuario.UserName ?? identificador,
            modelo.Contrasena,
            isPersistent: false,
            lockoutOnFailure: true);
        if (resultado.Succeeded)
        {
            if (usuario.DebeCambiarContrasena)
            {
                return RedirectToAction(nameof(ChangePassword));
            }

            return Url.IsLocalUrl(modelo.ReturnUrl)
                ? LocalRedirect(modelo.ReturnUrl!)
                : RedirectToAction("Index", "Home");
        }

        if (resultado.IsLockedOut)
        {
            logger.LogWarning(
                "Inicio de sesión rechazado: la cuenta {UserId} está bloqueada.",
                usuario.Id);
            ModelState.AddModelError(
                string.Empty,
                "Cuenta bloqueada temporalmente por intentos fallidos. Intente más tarde o comuníquese con Subgerencia.");
        }
        else if (resultado.IsNotAllowed)
        {
            logger.LogWarning(
                "Inicio de sesión no permitido para {UserId}. EmailConfirmed: {EmailConfirmed}; Activo: {Activo}.",
                usuario.Id,
                usuario.EmailConfirmed,
                usuario.Activo);
            ModelState.AddModelError(
                string.Empty,
                "La cuenta no está habilitada. Comuníquese con Subgerencia.");
        }
        else
        {
            logger.LogWarning(
                "Inicio de sesión rechazado: contraseña incorrecta para {UserId}.",
                usuario.Id);
            ModelState.AddModelError(string.Empty, "Usuario o contraseña incorrectos");
        }

        return View(modelo);
    }

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null || !usuario.Activo)
        {
            await signInManager.SignOutAsync();
            return Challenge();
        }

        usuario.DebeCambiarContrasena = false;
        usuario.ActualizadoPorUsuarioId = usuario.Id;
        usuario.ActualizadoUtc = DateTimeOffset.UtcNow;
        var resultado = await userManager.ChangePasswordAsync(
            usuario,
            modelo.ContrasenaActual,
            modelo.NuevaContrasena);
        if (!resultado.Succeeded)
        {
            usuario.DebeCambiarContrasena = true;
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(modelo);
        }

        await signInManager.RefreshSignInAsync(usuario);
        TempData["Mensaje"] = "La contraseña se actualizó correctamente.";
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Ingrese su usuario.")]
    public string Usuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese su contraseña.")]
    [DataType(DataType.Password)]
    public string Contrasena { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public sealed class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Ingrese su contraseña temporal.")]
    [DataType(DataType.Password)]
    public string ContrasenaActual { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese una contraseña nueva.")]
    [DataType(DataType.Password)]
    public string NuevaContrasena { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme la contraseña nueva.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NuevaContrasena), ErrorMessage = "Las contraseñas no coinciden.")]
    public string ConfirmarContrasena { get; set; } = string.Empty;
}
