using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Proyecto.Data;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Interfaces;

namespace Proyecto.Modules.InscripcionDigital.Services;

public sealed class SesionCiudadanaService(
    AppDbContext context,
    IConfiguration configuration,
    IOtpSender otpSender) : ISesionCiudadanaService
{
    private int VidaOtpMinutos =>
        Math.Max(1, configuration.GetValue("Otp:VidaMinutos", 10));
    private int MaxIntentos =>
        Math.Max(1, configuration.GetValue("Otp:MaxIntentosFallidos", 5));
    private int LongitudCodigo =>
        Math.Clamp(configuration.GetValue("Otp:LongitudCodigo", 6), 4, 8);
    private int VidaSesionMinutos =>
        Math.Max(5, configuration.GetValue("Sesion:VidaMinutos", 30));
    private string ClaveSecreta
    {
        get
        {
            var clave = configuration["Otp:ClaveSecreta"];
            if (string.IsNullOrWhiteSpace(clave) || Encoding.UTF8.GetByteCount(clave) < 32)
            {
                throw new InvalidOperationException("Otp:ClaveSecreta debe contener al menos 32 bytes.");
            }
            return clave;
        }
    }

    /// <summary>
    /// Crea una sesión nueva, persiste el hash del OTP y lo envía por SMS
    /// si el ciudadano tiene teléfono y el sender lo requiere.
    /// Devuelve (Token, CodigoOtp): el código solo se usa en desarrollo (pantalla).
    /// </summary>
    public async Task<(Guid Token, string Codigo)> CrearSesionConCodigoAsync(
        string dni, string ip, string? userAgent, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dni);
        var codigo = GenerarCodigo();
        var ahora = DateTimeOffset.UtcNow;

        var sesion = new SesionCiudadana
        {
            Token = Guid.NewGuid(),
            Dni = dni,
            OtpHash = CalcularHash(codigo),
            OtpExpiracion = ahora.AddMinutes(VidaOtpMinutos),
            CreadaUtc = ahora,
            UltimaActividadUtc = ahora,
            IpOrigen = ip,
            UserAgent = userAgent
        };

        context.SesionesCiudadanas.Add(sesion);
        await context.SaveChangesAsync(ct);

        // Enviar OTP: en producción busca el teléfono del ciudadano en el padrón
        if (otpSender.RequiereTelefono)
        {
            var telefono = await context.SolicitudesInscripcion
                .AsNoTracking()
                .Where(s => s.Dni == dni && s.Telefono != null)
                .OrderByDescending(s => s.FechaPresentacion)
                .Select(s => s.Telefono)
                .FirstOrDefaultAsync(ct)
                ?? await context.SolicitudesRevalidacion
                .AsNoTracking()
                .Where(s => s.Dni == dni && s.Telefono != null)
                .OrderByDescending(s => s.FechaPresentacion)
                .Select(s => s.Telefono)
                .FirstOrDefaultAsync(ct);

            if (telefono is not null)
                await otpSender.EnviarAsync(telefono, codigo, ct);
            // Si no hay teléfono registrado, el ciudadano debe usar el número de seguimiento
            // para contactar a la municipalidad (limitación documentada CF-01)
        }

        return (sesion.Token, codigo);
    }

    /// <summary>Implementación de ISesionCiudadanaService: solo devuelve el token.</summary>
    public async Task<Guid> CrearSesionAsync(
        string dni, string ip, string? userAgent, CancellationToken ct = default)
        => (await CrearSesionConCodigoAsync(dni, ip, userAgent, ct)).Token;

    public async Task<ResultadoVerificacion> VerificarOtpAsync(
        Guid token, string codigoIngresado, CancellationToken ct = default)
    {
        var sesion = await context.SesionesCiudadanas
            .FirstOrDefaultAsync(s => s.Token == token, ct);

        if (sesion is null) return ResultadoVerificacion.NoEncontrado;
        if (sesion.Invalidada) return ResultadoVerificacion.Bloqueado;
        if (sesion.OtpExpiracion < DateTimeOffset.UtcNow) return ResultadoVerificacion.Vencido;
        if (sesion.Verificada) return ResultadoVerificacion.Bloqueado;

        if (!CoincideHash(codigoIngresado.Trim(), sesion.OtpHash))
        {
            sesion.IntentosFallidos++;
            sesion.UltimaActividadUtc = DateTimeOffset.UtcNow;
            if (sesion.IntentosFallidos >= MaxIntentos)
                sesion.Invalidada = true;
            await context.SaveChangesAsync(ct);
            return sesion.Invalidada ? ResultadoVerificacion.Bloqueado : ResultadoVerificacion.Incorrecto;
        }

        sesion.Verificada = true;
        sesion.OtpHash = string.Empty;
        sesion.UltimaActividadUtc = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(ct);
        return ResultadoVerificacion.Correcto;
    }

    public async Task<SesionCiudadana?> ObtenerSesionActivaAsync(
        Guid token, CancellationToken ct = default)
    {
        var limite = DateTimeOffset.UtcNow.AddMinutes(-VidaSesionMinutos);
        var sesion = await context.SesionesCiudadanas
            .FirstOrDefaultAsync(s => s.Token == token
                && s.Verificada
                && !s.Invalidada
                && s.UltimaActividadUtc >= limite, ct);

        if (sesion is not null)
        {
            sesion.UltimaActividadUtc = DateTimeOffset.UtcNow;
            await context.SaveChangesAsync(ct);
        }

        return sesion;
    }

    /// <summary>
    /// Elimina sesiones vencidas usando ExecuteDeleteAsync para evitar cargar
    /// todas las filas en memoria en volúmenes grandes.
    /// </summary>
    public async Task<int> LimpiarSesionesExpiradasAsync(CancellationToken ct = default)
    {
        var limite = DateTimeOffset.UtcNow.AddMinutes(-VidaSesionMinutos * 2);
        return await context.SesionesCiudadanas
            .Where(s => s.UltimaActividadUtc < limite)
            .ExecuteDeleteAsync(ct);
    }

    /// <summary>
    /// Invalida la sesión cuyo token coincide exactamente.
    /// Pone <c>Invalidada = true</c> y vacía <c>OtpHash</c> para que no pueda
    /// reutilizarse aunque el ciudadano conserve la cookie.
    /// Solo toca la sesión correspondiente a ese token; no afecta otras sesiones.
    /// </summary>
    public async Task<bool> InvalidarSesionAsync(Guid token, CancellationToken ct = default)
    {
        var sesion = await context.SesionesCiudadanas
            .FirstOrDefaultAsync(s => s.Token == token, ct);

        if (sesion is null) return false;

        sesion.Invalidada = true;
        sesion.OtpHash = string.Empty;
        sesion.UltimaActividadUtc = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(ct);
        return true;
    }

    private string GenerarCodigo()
    {
        var max = (int)Math.Pow(10, LongitudCodigo);
        return RandomNumberGenerator.GetInt32(0, max).ToString().PadLeft(LongitudCodigo, '0');
    }

    private bool CoincideHash(string codigo, string hashAlmacenado)
    {
        if (string.IsNullOrWhiteSpace(hashAlmacenado)) return false;
        try
        {
            var hashIngresado = Convert.FromHexString(CalcularHash(codigo));
            var hashEsperado = Convert.FromHexString(hashAlmacenado);
            return CryptographicOperations.FixedTimeEquals(hashIngresado, hashEsperado);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private string CalcularHash(string codigo)
    {
        var clave = Encoding.UTF8.GetBytes(ClaveSecreta);
        var datos = Encoding.UTF8.GetBytes(codigo);
        return Convert.ToHexString(HMACSHA256.HashData(clave, datos));
    }
}
