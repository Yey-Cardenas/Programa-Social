using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Proyecto.Modules.Autenticacion.Models;

public sealed class DirigenteCreateViewModel
{
    [Required(ErrorMessage = "Ingrese el nombre de usuario.")]
    [StringLength(256)]
    public string Usuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese el correo electrónico.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [StringLength(256)]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Seleccione un comité.")]
    public int? ComiteId { get; set; }

    public IReadOnlyList<SelectListItem> Comites { get; set; } = [];
}
