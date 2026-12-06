using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Beneficiarios.Services;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Models;
using Proyecto.Modules.InscripcionDigital.Services;
using Proyecto.Modules.Revalidacion.Services;
using Proyecto.Shared.Auditoria;
using Xunit;

namespace Proyecto.Tests;

public sealed class InscripcionDigitalSubsanacionTests : IAsyncLifetime
{
    private readonly string _connectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Database=SubsanacionTests_{Guid.NewGuid():N};" +
        "Trusted_Connection=True;TrustServerCertificate=True";

    private AppDbContext _context = null!;
    private IConfiguration _config = null!;
    private const string TestUserId = "test-user-subsanacion";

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
                UserName = "test-user-sub",
                NormalizedUserName = "TEST-USER-SUB",
                Email = "sub@test.com",
                NormalizedEmail = "SUB@TEST.COM",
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
                ["Documentos:MaxPorSolicitud"] = "5",
                ["Documentos:RutaBase"] = Path.Combine(Path.GetTempPath(), "subsanacion-test-docs"),
                ["Revalidacion:Meses"] = "6",
                ["Revalidacion:DiasGracia"] = "30"
            }).Build();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    [Fact]
    public async Task Subsanacion_FlujoCompleto_ObservadaASubsanada()
    {
        var comite = new Comite { Nombre = "Comité Subsanación" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "88776655", "Elena", "Torres", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        Assert.True(pres.Exito);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        // La subsanación se autoriza por DNI; no se necesita token de sesión.

        // 1. Observar
        var obs = await service.ObservarAsync(
            solicitud.Id, "DNI ilegible", TestUserId, null);
        Assert.True(obs.Exito);

        // 2. Iniciar subsanación (ciudadano)
        var iniciar = await service.IniciarSubsanacionAsync(solicitud.Id, "88776655", null);
        Assert.True(iniciar.Exito);
        await _context.Entry(solicitud).ReloadAsync();
        Assert.Equal(EstadoSolicitud.EnSubsanacion, solicitud.Estado);

        // 3. Completar subsanación (ciudadano)
        var completar = await service.CompletarSubsanacionAsync(solicitud.Id, "88776655", null);
        Assert.True(completar.Exito);
        await _context.Entry(solicitud).ReloadAsync();
        Assert.Equal(EstadoSolicitud.Subsanada, solicitud.Estado);

        // 4. La bitácora registró las tres transiciones del ciudadano
        var bitacora = await _context.BitacoraInscripcion
            .Where(b => b.TipoSolicitud == TipoSolicitudBitacora.Inscripcion
                && b.SolicitudId == solicitud.Id
                && b.TipoActor == TipoActorBitacora.Ciudadano)
            .OrderBy(b => b.FechaUtc)
            .ToListAsync();
        Assert.Equal(3, bitacora.Count);
        Assert.Equal(EstadoSolicitud.EnSubsanacion, bitacora[1].EstadoNuevo);
        Assert.Equal(EstadoSolicitud.Subsanada, bitacora[2].EstadoNuevo);

        // 5. Desde Subsanada se puede aprobar
        var aprobar = await service.AprobarAsync(solicitud.Id, TestUserId, null);
        Assert.True(aprobar.Exito);
        await _context.Entry(solicitud).ReloadAsync();
        Assert.Equal(EstadoSolicitud.Aprobada, solicitud.Estado);
    }

    [Fact]
    public async Task Subsanacion_SinTokenCorrecto_Rechaza()
    {
        var comite = new Comite { Nombre = "Comité Token" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "77665544", "Raul", "Mendez", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        await service.ObservarAsync(solicitud.Id, "Revisar", TestUserId, null);

        // La subsanación se autoriza por DNI; no se necesita token de sesión.
        // DNI ajeno al de la solicitud
        var resultado = await service.IniciarSubsanacionAsync(
            solicitud.Id, "11111111", null);
        Assert.False(resultado.Exito);
    }

    [Fact]
    public async Task Documento_CambioEstadoSoloDesdeCargado()
    {
        var comite = new Comite { Nombre = "Comité DocEstado" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "66554433", "Ana", "Vega", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        // Crear documento directamente (Cargado por defecto)
        var doc = new DocumentoAdjunto
        {
            SolicitudInscripcionId = solicitud.Id,
            TipoDocumento = "DNI",
            NombreOriginal = "dni.pdf",
            NombreEnDisco = Guid.NewGuid().ToString("N"),
            RutaRelativa = $"inscripciones/{solicitud.Id}/{Guid.NewGuid():N}.bin",
            TipoContenido = "application/pdf",
            TamanioBytes = 15,
            CargadoUtc = DateTimeOffset.UtcNow
        };
        _context.DocumentosAdjuntos.Add(doc);
        await _context.SaveChangesAsync();

        var docService = CrearDocumentoService();

        // Cargado → Aceptado: permitido
        var aceptar = await docService.CambiarEstadoAsync(
            doc.Id, EstadoDocumento.Aceptado, TestUserId);
        Assert.True(aceptar);

        // Aceptado → Rechazado: prohibido (solo desde Cargado)
        var rechazar = await docService.CambiarEstadoAsync(
            doc.Id, EstadoDocumento.Rechazado, TestUserId);
        Assert.False(rechazar);
    }

    [Fact]
    public async Task Documento_MagicNumbersArchivoInvalido_Rechaza()
    {
        var comite = new Comite { Nombre = "Comité Magic" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "55443322", "Jose", "Rios", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        var docService = CrearDocumentoService();

        // EXE disfrazado de .pdf (MZ header)
        var bytes = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00 }
            .Concat(new byte[64]).ToArray();
        using var ms = new MemoryStream(bytes);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            docService.GuardarAsync(ms, "virus.pdf", bytes.Length, "DNI",
                solicitud.Id, null, null));
    }

    [Fact]
    public async Task Documento_PdfValido_SeGuardaYEsDescargable()
    {
        var comite = new Comite { Nombre = "Comité PdfOK" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "44332211", "Lucia", "Nina", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        var docService = CrearDocumentoService();

        var pdf = new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34 }
            .Concat(new byte[32]).ToArray();
        using var ms = new MemoryStream(pdf);

        var guardado = await docService.GuardarAsync(
            ms, "documento.pdf", pdf.Length, "DNI", solicitud.Id, null, null);

        Assert.Equal(EstadoDocumento.Cargado, guardado.Estado);
        Assert.Equal("application/pdf", guardado.TipoContenido);
        Assert.NotEqual("documento.pdf", guardado.NombreEnDisco);
        Assert.DoesNotContain(guardado.RutaRelativa, "wwwroot");

        var descargado = await docService.ObtenerAsync(guardado.Id);
        Assert.NotNull(descargado);
        Assert.Equal("documento.pdf", descargado!.Value.NombreOriginal);
    }

    [Fact]
    public async Task RevalidacionSubsanacion_FlujoCompleto()
    {
        var comite = new Comite { Nombre = "Comité RevSub" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var beneficiario = new Beneficiario
        {
            Dni = "33221100",
            Nombres = "Carmen",
            Apellidos = "Salas",
            ComiteId = comite.Id,
            Activo = true,
            FechaAltaUtc = DateTimeOffset.UtcNow.AddMonths(-7)
        };
        _context.Beneficiarios.Add(beneficiario);
        await _context.SaveChangesAsync();

        var service = CrearRevalidacionService();
        var dto = new PresentarRevalidacionDto(
            beneficiario.Id, "33221100", null, null, true, null);
        var pres = await service.PresentarAsync(dto);
        Assert.True(pres.Exito);

        var solicitud = await _context.SolicitudesRevalidacion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        await service.ObservarAsync(solicitud.Id, "Falta recibo", TestUserId, null);

        var iniciar = await service.IniciarSubsanacionAsync(solicitud.Id, "33221100", null);
        Assert.True(iniciar.Exito);

        var completar = await service.CompletarSubsanacionAsync(solicitud.Id, "33221100", null);
        Assert.True(completar.Exito);

        await _context.Entry(solicitud).ReloadAsync();
        Assert.Equal(EstadoSolicitud.Subsanada, solicitud.Estado);
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private SolicitudInscripcionService CrearInscripcionService()
    {
        var uow = new UnitOfWork(_context);
        var auditoria = new AuditoriaService(_context);
        var beneficiarioService = new BeneficiarioService(uow, auditoria);
        return new SolicitudInscripcionService(_context, beneficiarioService);
    }

    private SolicitudRevalidacionService CrearRevalidacionService()
    {
        var uow = new UnitOfWork(_context);
        var auditoria = new AuditoriaService(_context);
        var beneficiarioService = new BeneficiarioService(uow, auditoria);
        var revalidacionService = new RevalidacionService(_context, _config, beneficiarioService);
        return new SolicitudRevalidacionService(_context, beneficiarioService, revalidacionService);
    }

    private DocumentoService CrearDocumentoService() =>
        new(_context, _config);
}
