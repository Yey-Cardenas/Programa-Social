namespace Proyecto.Modules.InscripcionDigital.Models;

public sealed record ResultadoPresentacion(
    bool Exito,
    string? NumeroSeguimiento,
    string? Error);

public sealed record ResultadoAccion(bool Exito, string? Error);

public sealed record PresentarInscripcionDto(
    string Dni,
    string Nombres,
    string Apellidos,
    string? FechaNacimiento,
    string? Telefono,
    string? Direccion,
    int? ComiteId,
    int? ProgramaId,
    bool OtpVerificado,
    Guid? SesionToken);

public sealed record PresentarRevalidacionDto(
    int BeneficiarioId,
    string Dni,
    string? Telefono,
    string? DatosActualizados,
    bool OtpVerificado,
    Guid? SesionToken);
