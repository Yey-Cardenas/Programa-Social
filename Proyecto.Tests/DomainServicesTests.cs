using System.Security.Claims;
using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Proyecto.Data;
using Proyecto.Data.Interfaces;
using Proyecto.Modules.Autenticacion;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Autenticacion.Services;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Beneficiarios.Data;
using Proyecto.Modules.Beneficiarios.Interfaces;
using Proyecto.Modules.Beneficiarios.Services;
using Proyecto.Modules.Duplicados.Services;
using Proyecto.Modules.Duplicados.Entities;
using Proyecto.Modules.Duplicados.Interfaces;
using Proyecto.Modules.Notificaciones.Services;
using Proyecto.Modules.Notificaciones.Entities;
using Proyecto.Modules.Notificaciones.Interfaces;
using Proyecto.Modules.Revalidacion.Entities;
using Proyecto.Modules.Revalidacion.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Proyecto.Modules.Reportes.Services;
using Proyecto.Modules.Reportes.Interfaces;
using Proyecto.Modules.Reportes.Models;
using Proyecto.Modules.Staging.Entities;
using Proyecto.Modules.Staging.Services;
using Proyecto.Shared.Auditoria;
using Proyecto.Controllers;
using Proyecto.Modules.Beneficiarios.Models;
using Xunit;

namespace Proyecto.Tests;

public sealed class DomainServicesTests : IAsyncLifetime
{
    private readonly string _connectionString =
        $"Server=(localdb)\\MSSQLLocalDB;Database=ProyectoTests_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True";
    private AppDbContext _context = null!;

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_connectionString)
            .Options;
        _context = new AppDbContext(options);
        await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    [Fact]
    public async Task UnitOfWork_CommitsRepositoryChangesInTransaction()
    {
        var unitOfWork = new UnitOfWork(_context);
        await using var transaction = await unitOfWork.BeginTransactionAsync();

        await unitOfWork.Repository<Comite>().AddAsync(new Comite { Nombre = "Comite A" });
        await unitOfWork.SaveChangesAsync();
        await transaction.CommitAsync();

        Assert.True(await _context.Comites.AnyAsync(comite => comite.Nombre == "Comite A"));
    }

    [Fact]
    public async Task BeneficiarioIndex_AllowsInactiveDniButRejectsSecondActiveRecord()
    {
        var comite = await CrearComiteAsync();
        _context.Beneficiarios.Add(CrearBeneficiario(comite.Id, "12345678"));
        await _context.SaveChangesAsync();

        _context.Beneficiarios.Add(CrearBeneficiario(comite.Id, "12345678"));
        await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync());
        _context.ChangeTracker.Clear();

        _context.Beneficiarios.Add(CrearBeneficiario(comite.Id, "12345678", activo: false));
        await _context.SaveChangesAsync();
    }

    [Fact]
    public async Task Comite_RejectsDuplicateName()
    {
        var comite = await CrearComiteAsync();
        _context.Comites.Add(new Comite { Nombre = comite.Nombre });

        await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }

    [Fact]
    public async Task DirigenteCreation_AssignsSelectedCommitteeAndRequiresPasswordChange()
    {
        var comite = await CrearComiteAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(_connectionString));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();
        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        await RoleSeeder.EnsureRolesAsync(provider);

        var service = new DirigenteAccountService(
            scope.ServiceProvider.GetRequiredService<AppDbContext>(),
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>());
        var resultado = await service.CrearAsync(
            "dirigente.nuevo",
            "dirigente.nuevo@local.test",
            comite.Id,
            "personal-1");

        Assert.True(resultado.Resultado.Succeeded);
        Assert.NotNull(resultado.Usuario);
        Assert.NotNull(resultado.ContrasenaTemporal);
        Assert.Equal(comite.Id, resultado.Usuario.ComiteId);
        Assert.True(resultado.Usuario.DebeCambiarContrasena);
        Assert.True(await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>()
            .IsInRoleAsync(resultado.Usuario, IdentityRoles.DirigenteComite));
    }

    [Fact]
    public async Task ComitesController_AllowsOnlyPersonalSubGerenciaRole()
    {
        var atributo = typeof(ComitesController).GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>()
            .Single();
        var requisito = new RolesAuthorizationRequirement(atributo.Roles!.Split(','));
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        await using var provider = services.BuildServiceProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var dirigente = CrearPrincipalConRol(IdentityRoles.DirigenteComite);
        var personal = CrearPrincipalConRol(IdentityRoles.PersonalSubGerencia);

        Assert.False((await authorization.AuthorizeAsync(dirigente, null, requisito)).Succeeded);
        Assert.True((await authorization.AuthorizeAsync(personal, null, requisito)).Succeeded);
    }

    [Fact]
    public async Task AuditoriaService_PersistsUserUtcTimestampAndReason()
    {
        var comite = await CrearComiteAsync();
        var beneficiario = CrearBeneficiario(comite.Id, "23456789");
        _context.Beneficiarios.Add(beneficiario);
        await _context.SaveChangesAsync();
        var desde = DateTimeOffset.UtcNow;

        await new AuditoriaService(_context).RegistrarCambioAsync(
            new AuditEntry("usuario-1", beneficiario.Id, "Actualizacion", "Cambio de domicilio"));

        var cambio = await _context.HistorialCambios.SingleAsync();
        Assert.Equal("usuario-1", cambio.UsuarioId);
        Assert.Equal("Cambio de domicilio", cambio.Motivo);
        Assert.Equal(TimeSpan.Zero, cambio.FechaUtc.Offset);
        Assert.InRange(cambio.FechaUtc, desde, DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task BeneficiarioService_RejectsActiveDuplicateAndAuditsSuccessfulRegistration()
    {
        var comite = await CrearComiteAsync();
        var service = new BeneficiarioService(
            new UnitOfWork(_context),
            new AuditoriaService(_context));

        var registrado = await service.RegistrarAsync(
            CrearBeneficiario(comite.Id, "34567890"),
            "usuario-1",
            "Alta inicial");
        var duplicado = await service.RegistrarAsync(
            CrearBeneficiario(comite.Id, "34567890"),
            "usuario-1",
            "Reintento");

        Assert.True(registrado);
        Assert.False(duplicado);
        Assert.Single(await _context.HistorialCambios.ToListAsync());
        var alerta = await _context.AlertasDuplicados.SingleAsync();
        Assert.Equal(EstadoAlertaDuplicado.Pendiente, alerta.Estado);
        Assert.Equal("34567890", alerta.Dni);
        Assert.Equal("usuario-1", alerta.UsuarioReportaId);
        Assert.Equal(comite.Id, alerta.ComiteSolicitadoId);
        Assert.Equal("Nombre", alerta.NombresSolicitados);
        Assert.True(await new AlertasDuplicadosService(_context)
            .ConfirmarDuplicadoAsync(alerta.Id, "personal-1"));
        var confirmada = await _context.AlertasDuplicados.AsNoTracking()
            .SingleAsync(item => item.Id == alerta.Id);
        Assert.Equal(EstadoAlertaDuplicado.DuplicadoConfirmado, confirmada.Estado);
        Assert.Equal("personal-1", confirmada.ResueltaPorUsuarioId);
        Assert.NotNull(confirmada.ResueltaUtc);
    }

    [Fact]
    public async Task DuplicateAndReportServicesUseActiveBeneficiaries()
    {
        var comite = await CrearComiteAsync();
        _context.Beneficiarios.Add(CrearBeneficiario(comite.Id, "45678901"));
        _context.Beneficiarios.Add(CrearBeneficiario(comite.Id, "56789012", activo: false));
        await _context.SaveChangesAsync();

        var unitOfWork = new UnitOfWork(_context);
        var duplicateService = new DuplicateDetectionService(unitOfWork);
        var reportService = new ReportesService(_context);

        Assert.True(await duplicateService.DniActivoExisteAsync("45678901"));
        Assert.False(await duplicateService.DniActivoExisteAsync("56789012"));
        Assert.Equal(1, await reportService.ContarBeneficiariosActivosAsync());
    }

    [Fact]
    public async Task AlertasDuplicadosService_StoresResolverAndResolutionTime()
    {
        var alerta = await CrearAlertaDuplicadoAsync("67891234");
        var service = new AlertasDuplicadosService(_context);
        var desde = DateTimeOffset.UtcNow;

        Assert.True(await service.DescartarFalsoPositivoAsync(alerta.Id, "personal-2"));

        var resuelta = await _context.AlertasDuplicados.AsNoTracking()
            .SingleAsync(item => item.Id == alerta.Id);
        Assert.Equal(EstadoAlertaDuplicado.FalsoPositivo, resuelta.Estado);
        Assert.Equal("personal-2", resuelta.ResueltaPorUsuarioId);
        Assert.InRange(resuelta.ResueltaUtc!.Value, desde, DateTimeOffset.UtcNow);
        Assert.False(await service.ConfirmarDuplicadoAsync(alerta.Id, "personal-3"));
    }

    [Fact]
    public async Task ReportesService_AggregatesCoverageAndFiltersByCommittee()
    {
        var comiteA = await CrearComiteAsync();
        var comiteB = await CrearComiteAsync();
        var programaA = new Programa { Nombre = $"Programa-A-{Guid.NewGuid():N}" };
        var programaB = new Programa { Nombre = $"Programa-B-{Guid.NewGuid():N}" };
        _context.Programas.AddRange(programaA, programaB);
        await _context.SaveChangesAsync();

        var activoA = CrearBeneficiario(comiteA.Id, "40123456");
        activoA.Programas = [programaA];
        var inactivoA = CrearBeneficiario(comiteA.Id, "40234567", activo: false);
        inactivoA.Programas = [programaA, programaB];
        var activoB = CrearBeneficiario(comiteB.Id, "40345678");
        activoB.Programas = [programaB];
        _context.Beneficiarios.AddRange(activoA, inactivoA, activoB);
        await _context.SaveChangesAsync();

        var service = new ReportesService(_context);
        var completo = await service.ObtenerCoberturaAsync(null);
        var filtrado = await service.ObtenerCoberturaAsync(comiteA.Id);

        var filaA = Assert.Single(completo.PorComite, item => item.ComiteId == comiteA.Id);
        Assert.Equal(1, filaA.Activos);
        Assert.Equal(1, filaA.Inactivos);
        var programaAFila = Assert.Single(completo.PorPrograma, item => item.ProgramaId == programaA.Id);
        Assert.Equal(1, programaAFila.Activos);
        Assert.Equal(1, programaAFila.Inactivos);
        var programaBFila = Assert.Single(completo.PorPrograma, item => item.ProgramaId == programaB.Id);
        Assert.Equal(1, programaBFila.Activos);
        Assert.Equal(1, programaBFila.Inactivos);
        Assert.Single(filtrado.PorComite);
        Assert.Equal(2, filtrado.PorPrograma.Count);
        Assert.Equal(1, Assert.Single(filtrado.PorPrograma, item => item.ProgramaId == programaA.Id).Activos);
        Assert.Equal(0, Assert.Single(filtrado.PorPrograma, item => item.ProgramaId == programaB.Id).Activos);
    }

    [Fact]
    public async Task ReportesController_RestrictsLeaderCoverageToAssignedCommittee()
    {
        var comiteA = await CrearComiteAsync();
        var comiteB = await CrearComiteAsync();
        var usuario = new ApplicationUser
        {
            UserName = $"dirigente-{Guid.NewGuid():N}",
            ComiteId = comiteA.Id
        };
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(_connectionString));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();
        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True((await userManager.CreateAsync(usuario, "SecurePass!234")).Succeeded);

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, usuario.Id),
            new Claim(ClaimTypes.Role, IdentityRoles.DirigenteComite)
        ], "Test"));
        var controller = new ReportesController(
            _context,
            new ReportesService(_context),
            userManager)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            }
        };

        var result = Assert.IsType<ViewResult>(await controller.Cobertura(comiteB.Id, CancellationToken.None));
        var modelo = Assert.IsType<CoberturaViewModel>(result.Model);
        Assert.True(modelo.EsDirigente);
        Assert.Equal(comiteA.Id, modelo.ComiteId);
        Assert.Single(modelo.PorComite);
        Assert.DoesNotContain(modelo.PorComite, item => item.ComiteId == comiteB.Id);

        var exportResult = Assert.IsType<FileContentResult>(
            await controller.CoberturaCsv(comiteB.Id, CancellationToken.None));
        var csv = Encoding.UTF8.GetString(exportResult.FileContents);
        Assert.Contains(comiteA.Nombre, csv);
        Assert.DoesNotContain(comiteB.Nombre, csv);
    }

    [Fact]
    public async Task BeneficiarioService_InactivatesWithReasonAndAuditsHistory()
    {
        var comite = await CrearComiteAsync();
        var beneficiario = CrearBeneficiario(comite.Id, "78901234");
        _context.Beneficiarios.Add(beneficiario);
        await _context.SaveChangesAsync();

        var service = new BeneficiarioService(
            new UnitOfWork(_context),
            new AuditoriaService(_context));

        Assert.True(await service.InactivarAsync(
            beneficiario.Id, "usuario-1", "Cambio de condicion", comite.Id));
        Assert.False(beneficiario.Activo);
        var cambio = await _context.HistorialCambios.SingleAsync();
        Assert.Equal("Inactivacion", cambio.Operacion);
        Assert.Equal("usuario-1", cambio.UsuarioId);
        Assert.Equal("Cambio de condicion", cambio.Motivo);
        Assert.False(await service.InactivarAsync(
            beneficiario.Id, "usuario-1", "", comite.Id));
    }

    [Fact]
    public async Task BeneficiarioService_UpdatesAndAuditsModification()
    {
        var comite = await CrearComiteAsync();
        var beneficiario = CrearBeneficiario(comite.Id, "89012345");
        _context.Beneficiarios.Add(beneficiario);
        await _context.SaveChangesAsync();

        var datos = CrearBeneficiario(comite.Id, "89012345");
        datos.Nombres = "Nombre editado";
        var service = new BeneficiarioService(
            new UnitOfWork(_context),
            new AuditoriaService(_context));

        Assert.True(await service.ActualizarAsync(
            beneficiario.Id,
            datos,
            "usuario-1",
            "Cambio de domicilio",
            comite.Id));
        Assert.Equal("Nombre editado", beneficiario.Nombres);
        Assert.Equal("Actualizacion",
            (await _context.HistorialCambios.SingleAsync()).Operacion);
    }

    [Fact]
    public async Task RevalidationService_ReturnsOnlyPendingRecords()
    {
        var comite = await CrearComiteAsync();
        var beneficiario = CrearBeneficiario(comite.Id, "67890123");
        _context.Beneficiarios.Add(beneficiario);
        await _context.SaveChangesAsync();
        _context.Revalidaciones.AddRange(
            new RevalidacionBeneficiario
            {
                BeneficiarioId = beneficiario.Id,
                FechaProgramadaUtc = DateTime.UtcNow
            },
            new RevalidacionBeneficiario
            {
                BeneficiarioId = beneficiario.Id,
                FechaProgramadaUtc = DateTime.UtcNow,
                Estado = EstadoRevalidacion.Completa
            });
        await _context.SaveChangesAsync();

        var pendientes = await CrearServicioRevalidacion()
            .ObtenerPendientesAsync();

        Assert.Single(pendientes);
        Assert.Equal(EstadoRevalidacion.Pendiente, pendientes[0].Estado);
    }

    [Fact]
    public async Task RevalidationService_CalculatesPendingFromBeneficiaryAge()
    {
        var comite = await CrearComiteAsync();
        var beneficiario = CrearBeneficiario(comite.Id, "67890124");
        var revalidado = CrearBeneficiario(comite.Id, "67890130");
        beneficiario.FechaAltaUtc = DateTimeOffset.UtcNow.AddMonths(-7);
        revalidado.FechaAltaUtc = DateTimeOffset.UtcNow.AddMonths(-12);
        _context.Beneficiarios.AddRange(beneficiario, revalidado);
        await _context.SaveChangesAsync();
        _context.Revalidaciones.Add(new RevalidacionBeneficiario
        {
            BeneficiarioId = revalidado.Id,
            FechaProgramadaUtc = DateTime.UtcNow.AddMonths(-1),
            FechaResultadoUtc = DateTime.UtcNow.AddMonths(-1),
            Estado = EstadoRevalidacion.Completa
        });
        await _context.SaveChangesAsync();

        var pendientes = await CrearServicioRevalidacion().ObtenerPendientesAsync();

        var pendiente = Assert.Single(pendientes);
        Assert.Equal(beneficiario.Id, pendiente.BeneficiarioId);
        Assert.Equal(beneficiario.FechaAltaUtc.UtcDateTime.AddMonths(6), pendiente.FechaProgramadaUtc);
    }

    [Fact]
    public async Task RevalidationService_InactivatesOnlyAfterGraceAndAuditsTheReason()
    {
        var comite = await CrearComiteAsync();
        var beneficiario = CrearBeneficiario(comite.Id, "67890131");
        beneficiario.FechaAltaUtc = DateTimeOffset.UtcNow.AddMonths(-8);
        _context.Beneficiarios.Add(beneficiario);
        await _context.SaveChangesAsync();
        var service = CrearServicioRevalidacion();

        Assert.True(await service.InactivarPorFaltaRevalidacionAsync(
            beneficiario.Id,
            "usuario-personal",
            null));

        Assert.False(beneficiario.Activo);
        var cambio = await _context.HistorialCambios.SingleAsync();
        Assert.Equal("Falta de revalidación", cambio.Motivo);
    }

    [Fact]
    public async Task RevalidationService_RevalidatingRecordsUserAndClearsPending()
    {
        var comite = await CrearComiteAsync();
        var beneficiario = CrearBeneficiario(comite.Id, "67890125");
        beneficiario.FechaAltaUtc = DateTimeOffset.UtcNow.AddMonths(-7);
        _context.Beneficiarios.Add(beneficiario);
        await _context.SaveChangesAsync();
        var service = CrearServicioRevalidacion();

        var pendiente = Assert.Single(await service.ObtenerPendientesAsync());
        var notificacionFallida = new Notificacion
        {
            BeneficiarioId = beneficiario.Id,
            BeneficiarioActivoId = beneficiario.Id,
            RevalidacionId = pendiente.Id,
            Mensaje = "Revalidación pendiente",
            CreadaUtc = DateTimeOffset.UtcNow,
            Intentos = 1,
            Estado = EstadoNotificacion.Fallida
        };
        _context.Notificaciones.Add(notificacionFallida);
        await _context.SaveChangesAsync();

        Assert.True(await service.RevalidarAsync(beneficiario.Id, "usuario-revalida", null));
        Assert.Empty(await service.ObtenerPendientesAsync());
        var historial = await _context.Revalidaciones.SingleAsync();
        Assert.Equal(EstadoRevalidacion.Completa, historial.Estado);
        Assert.Equal("usuario-revalida", historial.UsuarioId);
        Assert.NotNull(historial.FechaResultadoUtc);
        Assert.Null(notificacionFallida.BeneficiarioActivoId);
    }

    [Fact]
    public async Task NotificationsService_DoesNotDuplicateForAnExistingRevalidation()
    {
        var comite = await CrearComiteAsync();
        var beneficiario = CrearBeneficiario(comite.Id, "67890126");
        beneficiario.FechaAltaUtc = DateTimeOffset.UtcNow.AddMonths(-7);
        _context.Beneficiarios.Add(beneficiario);
        await _context.SaveChangesAsync();
        var service = CrearServicioNotificaciones(new FakeNotificador(true));

        Assert.Equal(1, await service.ProcesarCicloAsync());
        Assert.Equal(0, await service.ProcesarCicloAsync());
        Assert.Single(await _context.Notificaciones.ToListAsync());
    }

    [Fact]
    public async Task NotificationsService_AllowsThreeRetriesAfterInitialFailure()
    {
        var comite = await CrearComiteAsync();
        var beneficiario = CrearBeneficiario(comite.Id, "67890127");
        beneficiario.FechaAltaUtc = DateTimeOffset.UtcNow.AddMonths(-7);
        _context.Beneficiarios.Add(beneficiario);
        await _context.SaveChangesAsync();
        var service = CrearServicioNotificaciones(new FakeNotificador(false));
        await service.ProcesarCicloAsync();
        var notificacion = await _context.Notificaciones.SingleAsync();

        Assert.True(await service.ReintentarAsync(notificacion.Id, null));
        Assert.True(await service.ReintentarAsync(notificacion.Id, null));
        Assert.True(await service.ReintentarAsync(notificacion.Id, null));
        Assert.False(await service.ReintentarAsync(notificacion.Id, null));

        Assert.Equal(4, notificacion.Intentos);
        Assert.Equal(EstadoNotificacion.Fallida, notificacion.Estado);
    }

    [Fact]
    public async Task NotificationsService_LimitsCreationToTwoHundredPerCycle()
    {
        var comite = await CrearComiteAsync();
        var beneficiarios = Enumerable.Range(1, 205)
            .Select(i =>
            {
                var beneficiario = CrearBeneficiario(comite.Id, (20000000 + i).ToString());
                beneficiario.FechaAltaUtc = DateTimeOffset.UtcNow.AddMonths(-7);
                return beneficiario;
            })
            .ToList();
        _context.Beneficiarios.AddRange(beneficiarios);
        await _context.SaveChangesAsync();
        var service = CrearServicioNotificaciones(new FakeNotificador(true));

        Assert.Equal(200, await service.ProcesarCicloAsync());
        Assert.Equal(200, await _context.Notificaciones.CountAsync());
        Assert.Equal(5, await service.ProcesarCicloAsync());
        Assert.Equal(205, await _context.Notificaciones.CountAsync());
    }

    [Fact]
    public async Task NotificationsService_CommitteeFilterHidesOtherCommittees()
    {
        var comiteA = await CrearComiteAsync();
        var comiteB = await CrearComiteAsync();
        var beneficiarioA = CrearBeneficiario(comiteA.Id, "67890128");
        var beneficiarioB = CrearBeneficiario(comiteB.Id, "67890129");
        beneficiarioA.FechaAltaUtc = DateTimeOffset.UtcNow.AddMonths(-7);
        beneficiarioB.FechaAltaUtc = DateTimeOffset.UtcNow.AddMonths(-7);
        _context.Beneficiarios.AddRange(beneficiarioA, beneficiarioB);
        await _context.SaveChangesAsync();
        var service = CrearServicioNotificaciones(new FakeNotificador(true));
        await service.ProcesarCicloAsync();

        var visibles = await service.ListarAsync(comiteA.Id);

        Assert.Single(visibles);
        Assert.Equal(comiteA.Id, visibles[0].Beneficiario.ComiteId);
        Assert.DoesNotContain(visibles, item => item.Beneficiario.ComiteId == comiteB.Id);
    }

    [Fact]
    public async Task BeneficiariosApi_PostRequiresSessionRejectsDuplicatesAndIsIdempotent()
    {
        var comite = await CrearComiteAsync();
        _context.Beneficiarios.Add(CrearBeneficiario(comite.Id, "67890132"));
        await _context.SaveChangesAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(_connectionString));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();
        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        Assert.True((await roleManager.CreateAsync(
            new IdentityRole(IdentityRoles.PersonalSubGerencia))).Succeeded);
        var usuario = new ApplicationUser
        {
            UserName = $"personal-{Guid.NewGuid():N}",
            Email = $"personal-{Guid.NewGuid():N}@local.test",
            EmailConfirmed = true
        };
        Assert.True((await userManager.CreateAsync(usuario, "SecurePass!234")).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(
            usuario,
            IdentityRoles.PersonalSubGerencia)).Succeeded);

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = new BeneficiarioService(
            new UnitOfWork(context),
            new AuditoriaService(context));
        var dtoDuplicado = new BeneficiarioDto
        {
            Dni = "67890132",
            Nombres = "Nombre duplicado",
            Apellidos = "Apellido",
            ComiteId = comite.Id
        };
        var sinSesion = CrearApiController(
            service,
            userManager,
            context,
            new ClaimsPrincipal(new ClaimsIdentity()));
        Assert.IsType<UnauthorizedResult>(
            (await sinSesion.Post(dtoDuplicado, CancellationToken.None)).Result);

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, usuario.Id)],
            "Test"));
        var controller = CrearApiController(service, userManager, context, principal);
        Assert.IsType<ConflictObjectResult>(
            (await controller.Post(dtoDuplicado, CancellationToken.None)).Result);

        var dtoNuevo = new BeneficiarioDto
        {
            Dni = "67890133",
            Nombres = "Nombre offline",
            Apellidos = "Apellido",
            ComiteId = comite.Id
        };
        var idLocal = Guid.NewGuid().ToString("D");
        Assert.IsType<CreatedAtActionResult>(
            (await controller.Post(dtoNuevo, CancellationToken.None, idLocal)).Result);
        Assert.IsType<CreatedAtActionResult>(
            (await controller.Post(dtoNuevo, CancellationToken.None, idLocal)).Result);
        Assert.Equal(1, await context.Beneficiarios.CountAsync(item => item.Dni == dtoNuevo.Dni));
        Assert.Equal(1, await context.RegistrosOfflineBeneficiarios.CountAsync());
    }

    [Fact]
    public void NotificationAndStagingServicesCreateDraftAndReportInvalidRows()
    {
        var borrador = new NotificacionService().CrearBorrador(1, "Revalidacion requerida");
        var errores = new StagingService(_context).ValidarRegistro(
            new RegistroStaging(2, 5, 5, "123", "", "", "", ""));

        Assert.Equal(1, borrador.BeneficiarioId);
        Assert.Equal(TimeSpan.Zero, new DateTimeOffset(borrador.CreadaUtc).Offset);
        Assert.Equal(5, errores.Count);
    }

    [Fact]
    public async Task ImportStaging_ImportsOnlyValidRowsAndIsIdempotent()
    {
        var comite = await CrearComiteAsync();
        var service = new StagingService(_context);
        var lote = await CargarCsvAsync(
            $"DNI,Nombres,Apellidos,Dirección,Comité\n" +
            $"12345678,Ana,Valida,Calle 1,{comite.Nombre}\n" +
            $"no-es-dni,Nombre inválido,Apellido,Calle 2,{comite.Nombre}");

        Assert.Equal(2, lote.TotalFilas);
        Assert.Equal(1, lote.FilasValidas);
        Assert.Equal(1, lote.FilasConError);
        Assert.Equal(0, await _context.Beneficiarios.CountAsync());

        var aprobacion = await service.AprobarAsync(lote.Id, "aprobador-1");
        var segundaAprobacion = await service.AprobarAsync(lote.Id, "aprobador-1");
        Assert.True(aprobacion.ImportacionRealizada);
        Assert.Equal(1, aprobacion.Importadas);
        Assert.Equal(1, aprobacion.Omitidas);
        Assert.False(segundaAprobacion.ImportacionRealizada);
        Assert.True(segundaAprobacion.YaAprobado);

        var beneficiario = await _context.Beneficiarios.SingleAsync();
        Assert.Equal("12345678", beneficiario.Dni);
        Assert.Equal(comite.Id, beneficiario.ComiteId);
        var historial = await _context.HistorialCambios.SingleAsync();
        Assert.Equal("aprobador-1", historial.UsuarioId);
        Assert.Equal($"Importación de lote {lote.Id}", historial.Motivo);
        Assert.Equal(EstadoLoteImportacion.Aprobado,
            (await _context.LotesImportacion.SingleAsync()).Estado);
    }

    [Fact]
    public async Task ImportStaging_DiscardRemovesRowsWithoutAddingBeneficiaries()
    {
        var comite = await CrearComiteAsync();
        var service = new StagingService(_context);
        var lote = await CargarCsvAsync(
            $"DNI,Nombres,Apellidos,Dirección,Comité\n12345678,Ana,Valida,Calle 1,{comite.Nombre}");

        Assert.True(await service.DescartarAsync(lote.Id, "descartador-1"));
        Assert.False(await service.DescartarAsync(lote.Id, "descartador-1"));
        Assert.Equal(0, await _context.Beneficiarios.CountAsync());
        Assert.Equal(0, await _context.FilasImportacionStaging.CountAsync());

        var descartado = await _context.LotesImportacion.SingleAsync();
        Assert.Equal(EstadoLoteImportacion.Descartado, descartado.Estado);
        Assert.Equal("descartador-1", descartado.UsuarioDescarteId);
        Assert.NotNull(descartado.FechaDescarteUtc);
    }

    [Fact]
    public async Task ImportStaging_RechecksActiveDniAndRollsBackTheWholeBatch()
    {
        var comite = await CrearComiteAsync();
        var service = new StagingService(_context);
        var lote = await CargarCsvAsync(
            $"DNI,Nombres,Apellidos,Dirección,Comité\n" +
            $"12345678,Ana,Primera,Calle 1,{comite.Nombre}\n" +
            $"87654321,Ana,Segunda,Calle 2,{comite.Nombre}");
        _context.Beneficiarios.Add(CrearBeneficiario(comite.Id, "87654321"));
        await _context.SaveChangesAsync();

        await Assert.ThrowsAsync<ImportacionCsvException>(
            () => service.AprobarAsync(lote.Id, "aprobador-1"));

        Assert.Equal(1, await _context.Beneficiarios.CountAsync());
        Assert.False(await _context.Beneficiarios.AnyAsync(item => item.Dni == "12345678"));
        Assert.Equal(EstadoLoteImportacion.Cargado,
            (await _context.LotesImportacion.SingleAsync()).Estado);
    }

    [Fact]
    public async Task ImportStaging_RejectsMoreThan500ValidRowsAtomically()
    {
        var comite = await CrearComiteAsync();
        var filas = Enumerable.Range(0, 501)
            .Select(indice =>
                $"{20000000 + indice},Nombre {indice},Apellido {indice},Calle,{comite.Nombre}");
        var contenido = "DNI,Nombres,Apellidos,Dirección,Comité\n"
            + string.Join('\n', filas);
        var lote = await CargarCsvAsync(contenido);

        var error = await Assert.ThrowsAsync<ImportacionCsvException>(
            () => new StagingService(_context).AprobarAsync(lote.Id, "aprobador-1"));

        Assert.Contains("500 beneficiarios", error.Message);
        Assert.Equal(0, await _context.Beneficiarios.CountAsync());
        Assert.Equal(EstadoLoteImportacion.Cargado,
            (await _context.LotesImportacion.SingleAsync()).Estado);
    }

    [Fact]
    public async Task ImportStaging_MarksRepeatedDniRowsAsInvalid()
    {
        var comite = await CrearComiteAsync();
        var lote = await CargarCsvAsync(
            $"DNI;Nombres;Apellidos;Dirección;Comité\n" +
            $"12345678;Ana;Uno;Calle 1;{comite.Nombre}\n" +
            $"12345678;Ana;Dos;Calle 2;{comite.Nombre}");

        Assert.Equal(0, lote.FilasValidas);
        Assert.Equal(2, lote.FilasConError);
        Assert.All(
            await _context.FilasImportacionStaging.ToListAsync(),
            fila => Assert.Contains("repetido", fila.MotivoError, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ImportStaging_AcceptsUtf8BomAndTrimmedCaseAccentInsensitiveHeaders()
    {
        var comite = await CrearComiteAsync();
        var lote = await CargarCsvAsync(
            "\uFEFF DNI , NOMBRES , Apellidos , Direccion , COMITE \n" +
            $"12345678,Ana,Valida,Calle 1,{comite.Nombre}");

        Assert.Equal(1, lote.FilasValidas);
        var fila = await _context.FilasImportacionStaging.SingleAsync();
        Assert.Equal(EstadoFilaImportacion.Valida, fila.Estado);
    }

    [Fact]
    public async Task ImportStaging_CommitteeLookupIgnoresCaseAccentsAndOuterSpaces()
    {
        var comite = new Comite { Nombre = "Comité Norte" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();

        var lote = await CargarCsvAsync(
            "DNI,Nombres,Apellidos,Dirección,Comité\n" +
            "12345678,Ana,Valida,Calle 1,  COMITE NORTE  ");

        Assert.Equal(1, lote.FilasValidas);
        Assert.Equal(comite.Id, (await _context.FilasImportacionStaging.SingleAsync()).ComiteId);
    }

    [Fact]
    public async Task ImportStaging_ApprovedBeneficiariesAreQueryableFromANewContext()
    {
        var comite = await CrearComiteAsync();
        var lote = await CargarCsvAsync(
            $"DNI,Nombres,Apellidos,Dirección,Comité\n" +
            $"12345678,Ana,Valida,Calle 1,{comite.Nombre}");
        var resultado = await new StagingService(_context)
            .AprobarAsync(lote.Id, "aprobador-1");
        Assert.True(resultado.ImportacionRealizada);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_connectionString)
            .Options;
        await using var contextoConsulta = new AppDbContext(options);
        var beneficiarios = await new BeneficiarioService(
            new UnitOfWork(contextoConsulta),
            new AuditoriaService(contextoConsulta))
            .ListarAsync(null);

        Assert.Single(beneficiarios);
        Assert.Equal("12345678", beneficiarios[0].Dni);
    }

    [Fact]
    public async Task ImportStaging_ExplainsEmptyAndUnrecognizedCsvFiles()
    {
        var service = new StagingService(_context);
        var archivoVacio = new MemoryStream(Array.Empty<byte>());
        var errorVacio = await Assert.ThrowsAsync<ImportacionCsvException>(() =>
            service.CargarAsync(archivoVacio, "vacio.csv", 0, "cargador-1"));
        var bytesEncabezadosIncorrectos = Encoding.UTF8.GetBytes("Codigo,Nombre\n123,Persona");
        var errorEncabezados = await Assert.ThrowsAsync<ImportacionCsvException>(() =>
            service.CargarAsync(
                new MemoryStream(bytesEncabezadosIncorrectos),
                "incorrecto.csv",
                bytesEncabezadosIncorrectos.Length,
                "cargador-1"));

        Assert.Contains("vacío", errorVacio.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Encabezados no reconocidos", errorEncabezados.Message);
    }

    [Fact]
    public async Task ImportarController_DeniesCommitteeLeaders()
    {
        var atributo = typeof(ImportarController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>()
            .Single();
        var requisito = new RolesAuthorizationRequirement(atributo.Roles!.Split(','));
        var dirigente = new AuthorizationHandlerContext(
            [requisito],
            CrearPrincipalConRol(IdentityRoles.DirigenteComite),
            null);
        var personal = new AuthorizationHandlerContext(
            [requisito],
            CrearPrincipalConRol(IdentityRoles.PersonalSubGerencia),
            null);

        await requisito.HandleAsync(dirigente);
        await requisito.HandleAsync(personal);

        Assert.False(dirigente.HasSucceeded);
        Assert.True(personal.HasSucceeded);
    }

    [Fact]
    public async Task CommitteeAuthorizationRestrictsLeadersAndAllowsMunicipalStaff()
    {
        var comiteA = await CrearComiteAsync();
        var comiteB = await CrearComiteAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(_connectionString));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();
        services.AddAuthorization(options =>
            options.AddPolicy("ComiteAccess", policy =>
                policy.RequireAuthenticatedUser().AddRequirements(new ComiteAccessRequirement())));
        services.AddScoped<IAuthorizationHandler, ComiteAccessHandler>();
        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        await RoleSeeder.EnsureRolesAsync(provider);
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True(await roleManager.RoleExistsAsync(IdentityRoles.DirigenteComite));
        Assert.True(await roleManager.RoleExistsAsync(IdentityRoles.PersonalSubGerencia));

        var dirigente = new ApplicationUser
        {
            UserName = "dirigente",
            ComiteId = comiteA.Id
        };
        Assert.True((await userManager.CreateAsync(dirigente, "SecurePass!234")).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(dirigente, IdentityRoles.DirigenteComite)).Succeeded);

        var personal = new ApplicationUser { UserName = "personal" };
        Assert.True((await userManager.CreateAsync(personal, "SecurePass!234")).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(personal, IdentityRoles.PersonalSubGerencia)).Succeeded);

        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var dirigentePrincipal = CrearPrincipal(dirigente.Id);
        var personalPrincipal = CrearPrincipal(personal.Id);

        Assert.True((await authorization.AuthorizeAsync(
            dirigentePrincipal, comiteA.Id, "ComiteAccess")).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(
            dirigentePrincipal, comiteB.Id, "ComiteAccess")).Succeeded);
        Assert.True((await authorization.AuthorizeAsync(
            personalPrincipal, comiteB.Id, "ComiteAccess")).Succeeded);
    }

    [Fact]
    public async Task DuplicateDetection_WithConfiguredBeneficiaryCount_UsesIndexAndCache()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.Development.json")
            .Build();
        var totalBeneficiarios = configuration.GetValue(
            DevelopmentDataSeeder.TotalBeneficiariosConfigurationKey,
            DevelopmentDataSeeder.DefaultTotalBeneficiarios);
        var comite = await CrearComiteAsync();
        var beneficiarios = Enumerable.Range(1, totalBeneficiarios)
            .Select(i => CrearBeneficiario(comite.Id, (10000000 + i).ToString()))
            .ToList();
        await _context.Beneficiarios.AddRangeAsync(beneficiarios);
        await _context.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new DuplicateDetectionService(new UnitOfWork(_context), cache);

        var sinCache = Stopwatch.StartNew();
        var dniBuscado = (10000000 + totalBeneficiarios).ToString();
        Assert.True(await service.DniActivoExisteAsync(dniBuscado));
        sinCache.Stop();

        var conCache = Stopwatch.StartNew();
        Assert.True(await service.DniActivoExisteAsync(dniBuscado));
        conCache.Stop();

        Assert.InRange(sinCache.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(10));
        Assert.InRange(conCache.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(1));
    }

    private async Task<Comite> CrearComiteAsync()
    {
        var comite = new Comite { Nombre = $"Comite-{Guid.NewGuid():N}" };
        _context.Comites.Add(comite);
        await _context.SaveChangesAsync();
        return comite;
    }

    private async Task<LoteImportacion> CargarCsvAsync(string contenido)
    {
        var bytes = Encoding.UTF8.GetBytes(contenido);
        return await new StagingService(_context).CargarAsync(
            new MemoryStream(bytes),
            "beneficiarios.csv",
            bytes.Length,
            "cargador-1");
    }

    private RevalidacionService CrearServicioRevalidacion() =>
        new(_context, CrearConfiguracion(), new BeneficiarioService(
            new UnitOfWork(_context),
            new AuditoriaService(_context)));

    private NotificacionesService CrearServicioNotificaciones(FakeNotificador notificador) =>
        new(
            _context,
            CrearServicioRevalidacion(),
            notificador,
            NullLogger<NotificacionesService>.Instance);

    private static BeneficiariosApiController CrearApiController(
        IBeneficiarioService beneficiarioService,
        UserManager<ApplicationUser> userManager,
        AppDbContext context,
        ClaimsPrincipal principal) =>
        new(beneficiarioService, userManager, context)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            }
        };

    private static IConfiguration CrearConfiguracion() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Revalidacion:Meses"] = "6",
                ["Revalidacion:DiasGracia"] = "30"
            })
            .Build();

    private async Task<AlertaDuplicado> CrearAlertaDuplicadoAsync(string dni)
    {
        var comite = await CrearComiteAsync();
        _context.Beneficiarios.Add(CrearBeneficiario(comite.Id, dni));
        await _context.SaveChangesAsync();

        var service = new BeneficiarioService(
            new UnitOfWork(_context),
            new AuditoriaService(_context));
        Assert.False(await service.RegistrarAsync(
            CrearBeneficiario(comite.Id, dni),
            "usuario-prueba",
            "Alta duplicada"));

        return await _context.AlertasDuplicados.SingleAsync();
    }

    private static Beneficiario CrearBeneficiario(int comiteId, string dni, bool activo = true) =>
        new()
        {
            Dni = dni,
            Nombres = "Nombre",
            Apellidos = "Apellido",
            ComiteId = comiteId,
            Activo = activo
        };

    private static ClaimsPrincipal CrearPrincipal(string usuarioId) =>
        new(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, usuarioId)],
            "Test"));

    private static ClaimsPrincipal CrearPrincipalConRol(string rol) =>
        new(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, rol)],
            "Test"));

    private sealed class FakeNotificador(bool resultado) : INotificador
    {
        public Task<bool> EnviarAsync(
            Notificacion notificacion,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(resultado);
    }
}
