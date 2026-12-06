using Proyecto.Modules.InscripcionDigital.Entities;

namespace Proyecto.Modules.InscripcionDigital.Interfaces;

public interface ISesionCiudadanaService
{
    /// <summary>Crea una sesión nueva, genera OTP y devuelve el token UUID de la cookie.</summary>
    Task<Guid> CrearSesionAsync(string dni, string ip, string? userAgent,
        CancellationToken ct = default);

    /// <summary>Devuelve true si el OTP es correcto y la sesión pasa a Verificada.</summary>
    Task<ResultadoVerificacion> VerificarOtpAsync(Guid token, string codigoIngresado,
        CancellationToken ct = default);

    /// <summary>Carga la sesión verificada activa o null si no existe/expiró.</summary>
    Task<SesionCiudadana?> ObtenerSesionActivaAsync(Guid token, CancellationToken ct = default);

    /// <summary>Elimina sesiones expiradas que no estén vinculadas a solicitudes activas.</summary>
    Task<int> LimpiarSesionesExpiradasAsync(CancellationToken ct = default);

    /// <summary>
    /// Invalida la sesión identificada por <paramref name="token"/>,
    /// bloqueando cualquier uso posterior aunque la cookie siga presente.
    /// Devuelve false si el token no existe.
    /// Solo afecta a la sesión exacta; no modifica otras sesiones.
    /// </summary>
    Task<bool> InvalidarSesionAsync(Guid token, CancellationToken ct = default);
}

public enum ResultadoVerificacion
{
    Correcto,
    Incorrecto,
    Vencido,
    Bloqueado,
    NoEncontrado
}
