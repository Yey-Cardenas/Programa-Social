using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Proyecto.Modules.InscripcionDigital.Interfaces;

namespace Proyecto.Modules.InscripcionDigital.Services;

/// <summary>
/// Sender de OTP vía Telesign SMS (API REST).
/// Requiere en appsettings (o App Settings de Azure):
///   Telesign:CustomerId — Customer ID de la cuenta Telesign
///   Telesign:ApiKey     — API Key de la cuenta Telesign
/// </summary>
public sealed class TelesignSmsSender(
    HttpClient http,
    IConfiguration configuration,
    ILogger<TelesignSmsSender> logger) : IOtpSender
{
    private const string Endpoint = "https://rest-api.telesign.com/v1/messaging";

    public bool RequiereTelefono => true;

    public async Task<bool> EnviarAsync(string telefono, string codigo, CancellationToken ct = default)
    {
        var customerId = configuration["Telesign:CustomerId"];
        var apiKey     = configuration["Telesign:ApiKey"];

        if (string.IsNullOrWhiteSpace(customerId) || string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogError(
                "TelesignSmsSender: faltan Telesign:CustomerId o Telesign:ApiKey en la configuración.");
            return false;
        }

        var to = NormalizarTelefono(telefono);   // formato 51987654321 (sin +)
        if (to is null)
        {
            logger.LogWarning("TelesignSmsSender: número de teléfono inválido.");
            return false;
        }

        var enmascarado = $"****{to[^4..]}";

        try
        {
            var mensaje = $"Municipalidad de Huamanga — Su código de verificación es: {codigo}. " +
                          $"Válido por 10 minutos. No lo comparta con nadie.";

            using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["phone_number"] = to,
                    ["message"]      = mensaje,
                    ["message_type"] = "OTP"
                })
            };

            var credenciales = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{customerId}:{apiKey}"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credenciales);

            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
            {
                logger.LogInformation("OTP enviado por Telesign a {To}", enmascarado);
                return true;
            }

            var cuerpo = await response.Content.ReadAsStringAsync(ct);
            logger.LogWarning("Telesign rechazó el envío a {To}: {Status} {Body}",
                enmascarado, (int)response.StatusCode, cuerpo);
            return false;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al enviar OTP por Telesign a {To}", enmascarado);
            return false;
        }
    }

    /// <summary>
    /// Telesign pide el número con código de país y SIN el signo +.
    /// 987654321 (9 dígitos, móvil Perú) -> 51987654321
    /// </summary>
    private static string? NormalizarTelefono(string telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono)) return null;
        var limpio = new string(telefono.Where(char.IsDigit).ToArray());
        if (limpio.Length == 9) return $"51{limpio}";
        if (limpio.Length == 11 && limpio.StartsWith("51")) return limpio;
        if (telefono.TrimStart().StartsWith('+') && limpio.Length >= 10) return limpio;
        return null;
    }
}