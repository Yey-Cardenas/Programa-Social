using System.ComponentModel.DataAnnotations;

namespace Proyecto.Modules.Comites.Models;

public sealed class ComiteFormViewModel
{
    [Required(ErrorMessage = "Ingrese el nombre del comité.")]
    [StringLength(150, ErrorMessage = "El nombre no puede superar 150 caracteres.")]
    public string Nombre { get; set; } = string.Empty;
}
