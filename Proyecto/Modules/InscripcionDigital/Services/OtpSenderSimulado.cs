using Microsoft.Extensions.Logging;
using Proyecto.Modules.InscripcionDigital.Interfaces;

namespace Proyecto.Modules.InscripcionDigital.Services;

/// <summary>
/// Sender de OTP para desarrollo: registra el código en el log y lo devuelve
/// al controlador para mostrarlo en pantalla. NUNCA usar en producción.
/// </summary>
public sealed class OtpSenderSimulado(ILogger<OtpSenderSimulado> logger) : IOtpSender
{
    public bool RequiereTelefono => false;

    public Task<bool> EnviarAsync(string telefono, string codigo, CancellationToken ct = default)
    {
        logger.LogInformation(
            "[DEV] Código OTP generado para {Telefono}: {Codigo}. " +
            "En producción este código llegaría por SMS.",
            string.IsNullOrEmpty(telefono) ? "(sin teléfono)" : $"****{telefono[^Math.Min(4, telefono.Length)..]}",
            codigo);
        return Task.FromResult(true);
    }
}
