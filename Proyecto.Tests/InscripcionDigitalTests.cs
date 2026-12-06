using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Proyecto.Data;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Beneficiarios.Services;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Interfaces;
using Proyecto.Modules.InscripcionDigital.Models;
using Proyecto.Modules.InscripcionDigital.Services;
using Proyecto.Modules.Revalidacion.Services;
using Proyecto.Shared.Auditoria;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Proyecto.Tests;

public sealed class InscripcionDigitalTests : IAsyncLifetime
{
    private readonly string _connectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Database=InscripcionTests_{Guid.NewGuid():N};" +
        "Trusted_Connection=True;TrustServerCertificate=True";

    private AppDbContext _context = null!;
    private IConfiguration _config = null!;
    private const string TestUserId = "test-user-id-xunit";

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_connectionString).Options;
        _context = new AppDbContext(options);
        await _context.Database.EnsureCreatedAsync();

        // Seed minimal Identity user for FK references
        if (!await _context.Users.AnyAsync(u => u.Id == TestUserId))
        {
            _context.Users.Add(new ApplicationUser
            {
                Id = TestUserId,
                UserName = "test-user",
                NormalizedUserName = "TEST-USER",
                Email = "test@test.com",
                NormalizedEmail = "TEST@TEST.COM",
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
                ["Revalidacion:Meses"] = "6",
                ["Revalidacion:DiasGracia"] = "30"
            }).Build();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    // â”€â”€ SesiÃ³n ciudadana â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task SesionCiudadana_VerificacionCorrecta_MarcaVerificada()
    {
        var service = new SesionCiudadanaService(_context, _config, new OtpSenderSimulado(Microsoft.Extensions.Logging.Abstractions.NullLogger<OtpSenderSimulado>.Instance));
        var (token, codigo) = await service.CrearSesionConCodigoAsync(
            "12345678", "127.0.0.1", null);

        var resultado = await service.VerificarOtpAsync(token, codigo);

        Assert.Equal(ResultadoVerificacion.Correcto, resultado);
        var sesion = await _context.SesionesCiudadanas
            .FirstOrDefaultAsync(s => s.Token == token);
        Assert.NotNull(sesion);
        Assert.True(sesion.Verificada);
    }

    [Fact]
    public async Task SesionCiudadana_IntentosFallidos_BloqueanSesion()
    {
        var service = new SesionCiudadanaService(_context, _config, new OtpSenderSimulado(Microsoft.Extensions.Logging.Abstractions.NullLogger<OtpSenderSimulado>.Instance));
        var (token, _) = await service.CrearSesionConCodigoAsync(
            "12345678", "127.0.0.1", null);

        for (var i = 0; i < 5; i++)
            await service.VerificarOtpAsync(token, "000000");

        var resultado = await service.VerificarOtpAsync(token, "000000");
        Assert.Equal(ResultadoVerificacion.Bloqueado, resultado);

        var sesion = await _context.SesionesCiudadanas
            .FirstOrDefaultAsync(s => s.Token == token);
        Assert.True(sesion!.Invalidada);
    }

    [Fact]
    public async Task SesionCiudadana_CodigoReutilizado_RechazaDespuesDeVerificar()
    {
        var service = new SesionCiudadanaService(_context, _config, new OtpSenderSimulado(Microsoft.Extensions.Logging.Abstractions.NullLogger<OtpSenderSimulado>.Instance));
        var (token, codigo) = await service.CrearSesionConCodigoAsync(
            "12345678", "127.0.0.1", null);

        await service.VerificarOtpAsync(token, codigo);
        var segundo = await service.VerificarOtpAsync(token, codigo);

        Assert.Equal(ResultadoVerificacion.Bloqueado, segundo);
    }

    // â”€â”€ Solicitud de inscripciÃ³n â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task Inscripcion_PresentarValida_CreaConNumeroSeguimiento()
    {
        var comite = new Comite { Nombre = "ComitÃ© Test Insc" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "11223344", "Ana", "GarcÃ­a", null, "987654321", null,
            comite.Id, null, false, null);

        var resultado = await service.PresentarAsync(dto);

        Assert.True(resultado.Exito);
        Assert.NotNull(resultado.NumeroSeguimiento);

        var solicitud = await _context.SolicitudesInscripcion
            .FirstOrDefaultAsync(s => s.NumeroSeguimiento == resultado.NumeroSeguimiento);
        Assert.NotNull(solicitud);
        Assert.Equal(EstadoSolicitud.Presentada, solicitud.Estado);
        Assert.Equal("11223344", solicitud.Dni);
    }

    [Fact]
    public async Task Inscripcion_DniDuplicadoActivo_DevuelveSeguimientoExistente()
    {
        var comite = new Comite { Nombre = "ComitÃ© Duplic" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "55667788", "Luis", "PÃ©rez", null, null, null,
            comite.Id, null, false, null);

        var primera = await service.PresentarAsync(dto);
        Assert.True(primera.Exito);

        var segunda = await service.PresentarAsync(dto);
        Assert.False(segunda.Exito);
        Assert.Equal(primera.NumeroSeguimiento, segunda.NumeroSeguimiento);
    }

    [Fact]
    public async Task Inscripcion_AprobarCreabeneficiarioYActualizaEstado()
    {
        // Arrange
        var comite = new Comite { Nombre = "ComitÃ© Aprueba" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "22334455", "MarÃ­a", "LÃ³pez", null, null, null,
            comite.Id, null, false, null);
        var presentacion = await service.PresentarAsync(dto);
        Assert.True(presentacion.Exito);

        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == presentacion.NumeroSeguimiento);

        // Act
        var accion = await service.AprobarAsync(solicitud.Id, TestUserId, null);

        // Assert
        Assert.True(accion.Exito);
        await _context.Entry(solicitud).ReloadAsync();
        Assert.Equal(EstadoSolicitud.Aprobada, solicitud.Estado);
        var beneficiario = await _context.Beneficiarios
            .FirstOrDefaultAsync(b => b.Dni == "22334455" && b.Activo);
        Assert.NotNull(beneficiario);
    }

    [Fact]
    public async Task Inscripcion_ObservarYRechazar_TransicionesCorrectas()
    {
        var comite = new Comite { Nombre = "ComitÃ© Obs" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "33445566", "Pedro", "Ruiz", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        var id = (await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!)).Id;

        var obs = await service.ObservarAsync(id, "Falta DNI", TestUserId, null);
        Assert.True(obs.Exito);

        // Desde Observada â†’ subsanar â†’ Subsanada â†’ rechazar (autorizado por DNI)
        var inic = await service.IniciarSubsanacionAsync(id, "33445566", null);
        Assert.True(inic.Exito);
        var comp = await service.CompletarSubsanacionAsync(id, "33445566", null);
        Assert.True(comp.Exito);

        var rechazo = await service.RechazarAsync(id, "Datos incorrectos", TestUserId, null);
        Assert.True(rechazo.Exito);

        var final = await _context.SolicitudesInscripcion.FindAsync(id);
        Assert.Equal(EstadoSolicitud.Rechazada, final!.Estado);
    }

    // â”€â”€ Solicitud de revalidaciÃ³n â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task Revalidacion_SinBeneficiarioActivo_DevuelveError()
    {
        var service = CrearRevalidacionService();
        var dto = new PresentarRevalidacionDto(
            999, "99887766", null, null, false, null);

        var resultado = await service.PresentarAsync(dto);
        Assert.False(resultado.Exito);
    }

    [Fact]
    public async Task Revalidacion_ConBeneficiarioActivo_CraSolicitud()
    {
        var comite = new Comite { Nombre = "ComitÃ© Rev Test" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var beneficiario = new Beneficiario
        {
            Dni = "44556677",
            Nombres = "Rosa",
            Apellidos = "Flores",
            ComiteId = comite.Id,
            Activo = true,
            FechaAltaUtc = DateTimeOffset.UtcNow.AddMonths(-7)
        };
        _context.Beneficiarios.Add(beneficiario);
        await _context.SaveChangesAsync();

        var service = CrearRevalidacionService();
        var dto = new PresentarRevalidacionDto(
            beneficiario.Id, "44556677", "987000111", null, true, null);

        var resultado = await service.PresentarAsync(dto);

        Assert.True(resultado.Exito);
        Assert.NotNull(resultado.NumeroSeguimiento);
    }

    // â”€â”€ BitÃ¡cora â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task Inscripcion_Presentar_RegistraEnBitacora()
    {
        var comite = new Comite { Nombre = "ComitÃ© Bitacora" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var service = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "66778899", "Juan", "Quispe", null, null, null,
            comite.Id, null, false, null);
        var pres = await service.PresentarAsync(dto);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == pres.NumeroSeguimiento!);

        var entradas = await _context.BitacoraInscripcion
            .Where(b => b.TipoSolicitud == TipoSolicitudBitacora.Inscripcion
                && b.SolicitudId == solicitud.Id)
            .ToListAsync();

        Assert.Single(entradas);
        Assert.Equal(EstadoSolicitud.Presentada, entradas[0].EstadoNuevo);
        Assert.Null(entradas[0].EstadoAnterior);
    }

    // â”€â”€ Helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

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
}

