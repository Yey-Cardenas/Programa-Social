using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Proyecto.Modules.Autenticacion.Entities;

namespace Proyecto.Controllers;

public sealed class AccountController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        View(new LoginViewModel { ReturnUrl = returnUrl });

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var usuario = await userManager.FindByNameAsync(modelo.Usuario);
        if (usuario is null || !usuario.Activo)
        {
            ModelState.AddModelError(string.Empty, "Usuario o contraseña incorrectos.");
            return View(modelo);
        }

        var resultado = await signInManager.PasswordSignInAsync(
            modelo.Usuario,
            modelo.Contrasena,
            isPersistent: false,
            lockoutOnFailure: false);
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

        ModelState.AddModelError(string.Empty, "Usuario o contraseña incorrectos.");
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
