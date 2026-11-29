using Microsoft.AspNetCore.Mvc.Rendering;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Revalidacion.Entities;

namespace Proyecto.Modules.Revalidacion.Models;

public sealed class RevalidacionIndexViewModel
{
    public required IReadOnlyList<RevalidacionBeneficiario> Pendientes { get; init; }
    public required IReadOnlyList<Beneficiario> BeneficiariosActivos { get; init; }
    public required IReadOnlyList<SelectListItem> Comites { get; init; }
    public int? ComiteId { get; init; }
    public bool EsPersonal { get; init; }
    public bool PuedeSimular { get; init; }
    public int Meses { get; init; }
    public int DiasGracia { get; init; }
}
