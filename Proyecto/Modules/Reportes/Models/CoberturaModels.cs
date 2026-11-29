using Microsoft.AspNetCore.Mvc.Rendering;

namespace Proyecto.Modules.Reportes.Models;

public sealed record CoberturaComite(
    int ComiteId,
    string Comite,
    int Activos,
    int Inactivos);

public sealed record CoberturaPrograma(
    int ProgramaId,
    string Programa,
    int Activos,
    int Inactivos);

public sealed record CoberturaReporte(
    IReadOnlyList<CoberturaComite> PorComite,
    IReadOnlyList<CoberturaPrograma> PorPrograma);

public sealed class CoberturaViewModel
{
    public int? ComiteId { get; init; }
    public bool EsDirigente { get; init; }
    public IReadOnlyList<SelectListItem> Comites { get; init; } = [];
    public IReadOnlyList<CoberturaComite> PorComite { get; init; } = [];
    public IReadOnlyList<CoberturaPrograma> PorPrograma { get; init; } = [];
}
