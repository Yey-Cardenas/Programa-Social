using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Proyecto.Data;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Interfaces;
using Proyecto.Modules.InscripcionDigital.Services;
using Xunit;

namespace Proyecto.Tests;

/// <summary>
/// Pruebas de invalidación de sesión ciudadana.
/// Verifica que el cierre de sesión deje la sesión inutilizable incluso
/// si el ciudadano conserva la cookie con el token.
/// La autenticación Identity del personal municipal no se toca aquí.
/// </summary>
public sealed class SesionCiudadanaInvalidarTests : IAsyncLifetime
{
    private readonly string _connectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Database=SesionInvalidar_{Guid.NewGuid():N};" +
        "Trusted_Connection=True;TrustServerCertificate=True";

    private AppDbContext _context = null!;
    private IConfiguration _config = null!;

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_connectionString).Options;
        _context = new AppDbContext(options);
        await _context.Database.EnsureCreatedAsync();

        _config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Otp:VidaMinutos"]          = "10",
                ["Otp:MaxIntentosFallidos"]  = "5",
                ["Otp:LongitudCodigo"]       = "6",
                ["Otp:ClaveSecreta"]         = "test-only-otp-secret-for-automated-tests-2026-0123456789",
                ["Sesion:VidaMinutos"]       = "30"
            })
            .Build();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    // ── Prueba 1: sesión activa se invalida correctamente ─────────────────────

    [Fact]
    public async Task InvalidarSesion_SesionActiva_MarcaInvalidadaYVaciaHash()
    {
        var svc = CrearServicio();
        var (token, _) = await svc.CrearSesionConCodigoAsync("12345678", "127.0.0.1", null);

        var resultado = await svc.InvalidarSesionAsync(token);

        Assert.True(resultado);

        var sesion = await _context.SesionesCiudadanas
            .AsNoTracking()
            .FirstAsync(s => s.Token == token);
        Assert.True(sesion.Invalidada);
        Assert.Equal(string.Empty, sesion.OtpHash);
    }

    // ── Prueba 2: token inexistente devuelve false sin excepción ──────────────

    [Fact]
    public async Task InvalidarSesion_TokenInexistente_DevuelveFalse()
    {
        var svc = CrearServicio();
        var tokenFicticio = Guid.NewGuid();

        // No debe lanzar excepción
        var resultado = await svc.InvalidarSesionAsync(tokenFicticio);

        Assert.False(resultado);
    }

    // ── Prueba 3: sesión invalidada no vuelve a obtenerse ─────────────────────

    [Fact]
    public async Task InvalidarSesion_YLuegaObtener_DevuelveNull()
    {
        var svc = CrearServicio();
        var (token, codigo) = await svc.CrearSesionConCodigoAsync("22334455", "127.0.0.1", null);

        // Verificar OTP para que la sesión quede Verificada
        await svc.VerificarOtpAsync(token, codigo);

        // Comprobar que antes de invalidar sí se obtiene
        var sesionAntes = await svc.ObtenerSesionActivaAsync(token);
        Assert.NotNull(sesionAntes);

        // Invalidar
        await svc.InvalidarSesionAsync(token);

        // Después de invalidar no debe devolverse
        var sesionDespues = await svc.ObtenerSesionActivaAsync(token);
        Assert.Null(sesionDespues);
    }

    // ── Prueba 4: invalidar solo afecta la sesión del token indicado ──────────

    [Fact]
    public async Task InvalidarSesion_NoAfectaOtrasSesiones()
    {
        var svc = CrearServicio();
        var (token1, codigo1) = await svc.CrearSesionConCodigoAsync("33445566", "127.0.0.1", null);
        var (token2, codigo2) = await svc.CrearSesionConCodigoAsync("77889900", "127.0.0.2", null);

        // Verificar ambas
        await svc.VerificarOtpAsync(token1, codigo1);
        await svc.VerificarOtpAsync(token2, codigo2);

        // Invalidar solo la primera
        await svc.InvalidarSesionAsync(token1);

        // La primera no existe como activa
        Assert.Null(await svc.ObtenerSesionActivaAsync(token1));

        // La segunda sigue activa
        Assert.NotNull(await svc.ObtenerSesionActivaAsync(token2));
    }

    // ── Prueba 5: invalidar una sesión ya invalidada es idempotente ───────────

    [Fact]
    public async Task InvalidarSesion_YaInvalidada_DevuelveTrueSinError()
    {
        var svc = CrearServicio();
        var (token, _) = await svc.CrearSesionConCodigoAsync("44556677", "127.0.0.1", null);

        await svc.InvalidarSesionAsync(token);

        // Segunda llamada: la sesión existe pero ya está invalidada
        var resultado = await svc.InvalidarSesionAsync(token);

        // Devuelve true porque la sesión existe (ya estaba invalidada, se confirma)
        Assert.True(resultado);

        var sesion = await _context.SesionesCiudadanas
            .AsNoTracking()
            .FirstAsync(s => s.Token == token);
        Assert.True(sesion.Invalidada);
    }

    // ── Prueba 6: ObtenerSesionActivaAsync rechaza sesiones invalidadas ───────

    [Fact]
    public async Task ObtenerSesionActiva_SesionInvalidada_DevuelveNull()
    {
        var svc = CrearServicio();
        var (token, _) = await svc.CrearSesionConCodigoAsync("55667788", "127.0.0.1", null);

        // Crear una sesión marcada directamente como invalidada en DB
        var sesion = await _context.SesionesCiudadanas
            .FirstAsync(s => s.Token == token);
        sesion.Verificada = true;
        sesion.Invalidada = true;
        await _context.SaveChangesAsync();

        var resultado = await svc.ObtenerSesionActivaAsync(token);

        Assert.Null(resultado);
    }

    // ── Helper ────────────────────────────────────────────────────────────────

    private SesionCiudadanaService CrearServicio() =>
        new(_context, _config, new OtpSenderSimulado(NullLogger<OtpSenderSimulado>.Instance));
}
