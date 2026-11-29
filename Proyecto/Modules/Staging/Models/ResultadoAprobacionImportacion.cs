namespace Proyecto.Modules.Staging.Models;

public sealed record ResultadoAprobacionImportacion(
    bool ImportacionRealizada,
    bool YaAprobado,
    int Importadas,
    int Omitidas)
{
    public static ResultadoAprobacionImportacion NoDisponible { get; } = new(false, false, 0, 0);
}
