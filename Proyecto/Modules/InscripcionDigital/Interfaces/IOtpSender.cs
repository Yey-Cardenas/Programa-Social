namespace Proyecto.Modules.InscripcionDigital.Interfaces;

/// <summary>
/// Canal de envío del código OTP al ciudadano.
/// En desarrollo: imprime en pantalla (OtpSenderSimulado).
/// En producción: envía SMS vía Azure Communication Services (AcsSmsSender).
/// Para agregar WhatsApp en el futuro: implementar otra clase y registrarla.
/// </summary>
public interface IOtpSender
{
    /// <summary>
    /// Envía el código OTP al teléfono indicado.
    /// Retorna true si el envío fue aceptado por el proveedor.
    /// </summary>
    Task<bool> EnviarAsync(string telefono, string codigo, CancellationToken ct = default);

    /// <summary>
    /// Indica si este sender puede entregar sin un teléfono (modo pantalla en dev).
    /// </summary>
    bool RequiereTelefono { get; }
}
