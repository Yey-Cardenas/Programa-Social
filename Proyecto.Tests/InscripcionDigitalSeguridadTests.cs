using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Beneficiarios.Services;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Models;
using Proyecto.Modules.InscripcionDigital.Services;
using Proyecto.Shared.Auditoria;
using Xunit;

namespace Proyecto.Tests;

/// <summary>
/// Pruebas de seguridad adicionales para el módulo InscripcionDigital.
/// Cubre escenarios D (DNI incorrecto en subsanación), E (PNG válido) y F (límite de documentos).
/// 
/// NOTA sobre Tarea 7G: el servicio SolicitudInscripcionService.PresentarAsync acepta solicitudes
/// independientemente de si OtpVerificado es true o false. La verificación de sesión activa se
/// realiza en el InscripcionController mediante ObtenerSesionActivaAsync() antes de llamar al
/// servicio. Este diseño es correcto: el servicio es agnóstico a la sesión HTTP, lo que facilita
/// las pruebas unitarias y permite reutilización en contextos no-web futuros.
/// </summary>
public sealed class InscripcionDigitalSeguridadTests : IAsyncLifetime
{
    private readonly string _connectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Database=SeguridadTests_{Guid.NewGuid():N};" +
        "Trusted_Connection=True;TrustServerCertificate=True";

    private AppDbContext _context = null!;
    private IConfiguration _config = null!;
    private const string TestUserId = "test-user-seguridad";

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_connectionString).Options;
        _context = new AppDbContext(options);
        await _context.Database.EnsureCreatedAsync();

        if (!await _context.Users.AnyAsync(u => u.Id == TestUserId))
        {
            _context.Users.Add(new ApplicationUser
            {
                Id = TestUserId,
                UserName = "test-user-seg",
                NormalizedUserName = "TEST-USER-SEG",
                Email = "seg@test.com",
                NormalizedEmail = "SEG@TEST.COM",
                EmailConfirmed = true,
                SecurityStamp = Guid.NewGuid().ToString()
            });
            await _context.SaveChangesAsync();
        }

        _config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Otp:VidaMinutos"] = "10",
                ["Otp:MaxIntentosFallidos"] = "5",
                ["Otp:LongitudCodigo"] = "6",
                ["Otp:ClaveSecreta"] = "test-only-otp-secret-for-automated-tests-2026-0123456789",
                ["Sesion:VidaMinutos"] = "30",
                ["Documentos:TamanioMaximoMb"] = "5",
                ["Documentos:MaxPorSolicitud"] = "3",
                ["Documentos:RutaBase"] = Path.Combine(Path.GetTempPath(), "seguridad-test-docs"),
                ["Revalidacion:Meses"] = "6",
                ["Revalidacion:DiasGracia"] = "30"
            }).Build();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    // ── Tarea 7D: Subsanación con DNI incorrecto ─────────────────────────────

    /// <summary>
    /// Prueba D: intentar subsanar con un DNI diferente al de la solicitud debe fallar.
    /// La autorización de subsanación se basa en el DNI de la sesión ciudadana activa.
    /// </summary>
    [Fact]
    public async Task Subsanacion_ConDniIncorrecto_Rechaza()
    {
        var comite = new Comite { Nombre = "Comité Seg-D" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "12121212", "Carlos", "Ruiz", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        Assert.True(pres.Exito);

        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        // Poner en estado Observada para poder intentar subsanar
        await service.ObservarAsync(solicitud.Id, "Falta documento", TestUserId, null);

        // Intentar subsanar con un DNI diferente al de la solicitud
        var resultado = await service.IniciarSubsanacionAsync(
            solicitud.Id, "99999999", null);

        Assert.False(resultado.Exito);
        Assert.Contains("permisos", resultado.Error, StringComparison.OrdinalIgnoreCase);

        // Verificar que la solicitud sigue en Observada
        await _context.Entry(solicitud).ReloadAsync();
        Assert.Equal(EstadoSolicitud.Observada, solicitud.Estado);
    }

    // ── Tarea 7E: Documento PNG válido ───────────────────────────────────────

    /// <summary>
    /// Prueba E: un archivo con magic number PNG (89 50 4E 47) debe aceptarse correctamente.
    /// </summary>
    [Fact]
    public async Task Documento_PngValido_MagicNumber_SeAcepta()
    {
        var comite = new Comite { Nombre = "Comité Seg-E" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "23232323", "Laura", "Paz", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        var docService = CrearDocumentoService();

        // PNG válido: magic number 89 50 4E 47 0D 0A 1A 0A (firma PNG estándar)
        var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }
            .Concat(new byte[64]).ToArray();
        using var ms = new MemoryStream(pngBytes);

        var guardado = await docService.GuardarAsync(
            ms, "foto.png", pngBytes.Length, "FotoDNI", solicitud.Id, null, null);

        Assert.Equal(EstadoDocumento.Cargado, guardado.Estado);
        Assert.Equal("image/png", guardado.TipoContenido);
        Assert.Equal("foto.png", guardado.NombreOriginal);
        // Verificar que el nombre en disco es UUID (no revela info original)
        Assert.DoesNotContain("foto", guardado.NombreEnDisco, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Un archivo con extensión .png pero cabecera de EXE (MZ) debe rechazarse.
    /// </summary>
    [Fact]
    public async Task Documento_PngConCabeceraExe_Rechaza()
    {
        var comite = new Comite { Nombre = "Comité Seg-E2" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "34343434", "Mario", "Vela", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        var docService = CrearDocumentoService();

        // EXE disfrazado de PNG
        var exeBytes = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00 }
            .Concat(new byte[64]).ToArray();
        using var ms = new MemoryStream(exeBytes);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            docService.GuardarAsync(ms, "malware.png", exeBytes.Length, "FotoDNI",
                solicitud.Id, null, null));
    }

    // ── Tarea 7F: Límite de documentos por solicitud ─────────────────────────

    /// <summary>
    /// Prueba F: superar MaxPorSolicitud (3 en config de test) debe lanzar InvalidOperationException.
    /// </summary>
    [Fact]
    public async Task Documento_SuperaLimiteMaxPorSolicitud_Rechaza()
    {
        var comite = new Comite { Nombre = "Comité Seg-F" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "45454545", "Sofia", "Cruz", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        var docService = CrearDocumentoService();

        // PDF mínimo válido
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34 }
            .Concat(new byte[32]).ToArray();

        // Subir 3 documentos (MaxPorSolicitud = 3 en la config de test)
        for (var i = 0; i < 3; i++)
        {
            using var ms = new MemoryStream(pdfBytes);
            await docService.GuardarAsync(ms, $"doc{i}.pdf", pdfBytes.Length, "DNI",
                solicitud.Id, null, null);
        }

        // El 4to documento debe rechazarse
        using var msExtra = new MemoryStream(pdfBytes);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            docService.GuardarAsync(msExtra, "doc_extra.pdf", pdfBytes.Length, "DNI",
                solicitud.Id, null, null));

        Assert.Contains("3", ex.Message); // debe mencionar el límite
    }

    /// <summary>
    /// Un documento reemplazado (estado Reemplazado) no cuenta contra el límite,
    /// por lo que un reemplazo de rechazado no debe bloquearse.
    /// </summary>
    [Fact]
    public async Task Documento_ReemplazarNoContaContraLimite()
    {
        var comite = new Comite { Nombre = "Comité Seg-F2" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "56565656", "Diego", "Lara", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        var docService = CrearDocumentoService();
        var pdfBytes = new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34 }
            .Concat(new byte[32]).ToArray();

        // Subir 3 documentos
        DocumentoAdjunto? primerDoc = null;
        for (var i = 0; i < 3; i++)
        {
            using var ms = new MemoryStream(pdfBytes);
            var doc = await docService.GuardarAsync(ms, $"doc{i}.pdf", pdfBytes.Length, "DNI",
                solicitud.Id, null, null);
            if (i == 0) primerDoc = doc;
        }

        // Rechazar el primero para poder reemplazarlo
        await docService.CambiarEstadoAsync(primerDoc!.Id, EstadoDocumento.Rechazado, TestUserId);

        // El reemplazo debe proceder aunque ya haya 3 activos
        // (porque el rechazado pasa a Reemplazado y libera el cupo)
        using var msRe = new MemoryStream(pdfBytes);
        var nuevo = await docService.ReemplazarAsync(msRe, "doc0_v2.pdf", pdfBytes.Length,
            "DNI", primerDoc.Id, null);

        Assert.Equal(EstadoDocumento.Cargado, nuevo.Estado);
        Assert.Equal(primerDoc.Id, nuevo.DocumentoReemplazadoId);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private SolicitudInscripcionService CrearInscripcionService()
    {
        var uow = new UnitOfWork(_context);
        var auditoria = new AuditoriaService(_context);
        var beneficiarioService = new BeneficiarioService(uow, auditoria);
        return new SolicitudInscripcionService(_context, beneficiarioService);
    }

    private DocumentoService CrearDocumentoService() => new(_context, _config);
}
