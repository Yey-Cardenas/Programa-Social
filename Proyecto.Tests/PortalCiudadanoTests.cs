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
/// Pruebas del Portal del Ciudadano: notificaciones ciudadanas,
/// generación automática por eventos y ChatbotMotor.
/// </summary>
public sealed class PortalCiudadanoTests : IAsyncLifetime
{
    private readonly string _conn =
        $"Server=(localdb)\\MSSQLLocalDB;Database=PortalTests_{Guid.NewGuid():N};" +
        "Trusted_Connection=True;TrustServerCertificate=True";

    private AppDbContext _context = null!;
    private IConfiguration _config = null!;
    private const string TestUserId = "test-portal-user";
    private const string DniTest = "11223344";

    public async Task InitializeAsync()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_conn).Options;
        _context = new AppDbContext(opts);
        await _context.Database.EnsureCreatedAsync();

        if (!await _context.Users.AnyAsync(u => u.Id == TestUserId))
        {
            _context.Users.Add(new ApplicationUser
            {
                Id = TestUserId,
                UserName = "portal-user",
                NormalizedUserName = "PORTAL-USER",
                Email = "portal@test.com",
                NormalizedEmail = "PORTAL@TEST.COM",
                EmailConfirmed = true,
                SecurityStamp = Guid.NewGuid().ToString()
            });
            await _context.SaveChangesAsync();
        }

        _config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Revalidacion:Meses"] = "6",
                ["Revalidacion:DiasGracia"] = "30"
            }).Build();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    // ── 1. Generación de notificación al presentar inscripción ────────────────

    [Fact]
    public async Task Presentar_Inscripcion_GeneraNotificacionPresentada()
    {
        var comite = await CrearComiteAsync("Comité Notif");
        var svc = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            DniTest, "Ana", "Flores", null, null, null,
            comite.Id, null, false, null);

        var resultado = await svc.PresentarAsync(dto);
        Assert.True(resultado.Exito);

        var notifs = await _context.NotificacionesCiudadano
            .Where(n => n.Dni == DniTest).ToListAsync();
        Assert.Single(notifs);
        Assert.Equal(TipoNotificacionCiudadano.SolicitudPresentada, notifs[0].Tipo);
        Assert.False(notifs[0].Leida);
        Assert.Equal(resultado.NumeroSeguimiento, notifs[0].NumeroSeguimiento);
    }

    // ── 2. No duplica la notificación si se reintenta la misma acción ─────────

    [Fact]
    public async Task Notificacion_NoDuplica_MismoTipoYSeguimiento()
    {
        var comite = await CrearComiteAsync("Comité NoDup");
        var svc = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "55443322", "Rosa", "Paz", null, null, null,
            comite.Id, null, false, null);

        var r1 = await svc.PresentarAsync(dto);
        Assert.True(r1.Exito);

        // Intentar registrar la misma notificación manualmente
        await NotificacionCiudadanoHelper.RegistrarAsync(
            _context, "55443322", TipoNotificacionCiudadano.SolicitudPresentada,
            "Duplicado", "Msg duplicado",
            TipoSolicitudBitacora.Inscripcion, r1.NumeroSeguimiento);
        await _context.SaveChangesAsync();

        var total = await _context.NotificacionesCiudadano
            .CountAsync(n => n.Dni == "55443322"
                && n.Tipo == TipoNotificacionCiudadano.SolicitudPresentada);
        Assert.Equal(1, total); // índice único filtrado previene el duplicado
    }

    // ── 3. Notificación de observación al observar solicitud ──────────────────

    [Fact]
    public async Task Observar_Solicitud_GeneraNotificacionObservada()
    {
        var comite = await CrearComiteAsync("Comité Obs");
        var svc = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "66778899", "Elena", "Gomez", null, null, null,
            comite.Id, null, false, null);
        var r = await svc.PresentarAsync(dto);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == r.NumeroSeguimiento!);

        await svc.ObservarAsync(solicitud.Id, "Falta DNI legible", TestUserId, null);

        var notifObs = await _context.NotificacionesCiudadano
            .Where(n => n.Dni == "66778899"
                && n.Tipo == TipoNotificacionCiudadano.SolicitudObservada)
            .ToListAsync();
        Assert.Single(notifObs);
    }

    // ── 4. Notificación de aprobación al aprobar solicitud ────────────────────

    [Fact]
    public async Task Aprobar_Solicitud_GeneraNotificacionAprobada()
    {
        var comite = await CrearComiteAsync("Comité Aprueba");
        var svc = CrearInscripcionService();
        var dto = new PresentarInscripcionDto(
            "77889900", "Julia", "Pérez", null, null, null,
            comite.Id, null, false, null);
        var r = await svc.PresentarAsync(dto);
        var solicitud = await _context.SolicitudesInscripcion
            .FirstAsync(s => s.NumeroSeguimiento == r.NumeroSeguimiento!);

        await svc.AprobarAsync(solicitud.Id, TestUserId, null);

        var notifApr = await _context.NotificacionesCiudadano
            .Where(n => n.Dni == "77889900"
                && n.Tipo == TipoNotificacionCiudadano.SolicitudAprobada)
            .ToListAsync();
        Assert.Single(notifApr);
    }

    // ── 5. Servicio de notificaciones ciudadanas ──────────────────────────────

    [Fact]
    public async Task NotificacionService_ListarYMarcarLeida()
    {
        var svc = new NotificacionCiudadanoService(_context);

        await NotificacionCiudadanoHelper.RegistrarAsync(
            _context, "12345678", TipoNotificacionCiudadano.Informacion,
            "Título A", "Mensaje A", null, null);
        await NotificacionCiudadanoHelper.RegistrarAsync(
            _context, "12345678", TipoNotificacionCiudadano.Informacion,
            "Título B", "Mensaje B", null, null);
        await _context.SaveChangesAsync();

        var lista = await svc.ListarPorDniAsync("12345678");
        Assert.Equal(2, lista.Count);

        var conteo = await svc.ContarNoLeidasAsync("12345678");
        Assert.Equal(2, conteo);

        var id = lista[0].Id;
        var ok = await svc.MarcarLeidaAsync(id, "12345678");
        Assert.True(ok);

        var conteoPost = await svc.ContarNoLeidasAsync("12345678");
        Assert.Equal(1, conteoPost);
    }

    [Fact]
    public async Task NotificacionService_MarcarLeida_RechazaDniAjeno()
    {
        var svc = new NotificacionCiudadanoService(_context);

        await NotificacionCiudadanoHelper.RegistrarAsync(
            _context, "88887777", TipoNotificacionCiudadano.Informacion,
            "Solo mío", "Msg", null, null);
        await _context.SaveChangesAsync();

        var id = (await _context.NotificacionesCiudadano
            .FirstAsync(n => n.Dni == "88887777")).Id;

        // DNI diferente no puede marcarla
        var ok = await svc.MarcarLeidaAsync(id, "11111111");
        Assert.False(ok);
    }

    [Fact]
    public async Task NotificacionService_MarcarTodas()
    {
        var svc = new NotificacionCiudadanoService(_context);

        await NotificacionCiudadanoHelper.RegistrarAsync(
            _context, "99998888", TipoNotificacionCiudadano.Informacion,
            "N1", "M", null, null);
        await NotificacionCiudadanoHelper.RegistrarAsync(
            _context, "99998888", TipoNotificacionCiudadano.SolicitudAprobada,
            "N2", "M", null, "SEG001");
        await _context.SaveChangesAsync();

        var marcadas = await svc.MarcarTodasLeidasAsync("99998888");
        Assert.Equal(2, marcadas);

        var pendientes = await svc.ContarNoLeidasAsync("99998888");
        Assert.Equal(0, pendientes);
    }

    // ── 6. ChatbotMotor ───────────────────────────────────────────────────────

    [Fact]
    public void Chatbot_SinSesion_RespondeGeneral()
    {
        var r = ChatbotMotor.Responder("¿Cómo me inscribo?", null);
        Assert.False(string.IsNullOrEmpty(r));
        Assert.Contains("inscripción", r, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Chatbot_ConSesion_RespondePersonalizado()
    {
        var solicitud = new SolicitudInscripcion
        {
            Dni = "12345678",
            Nombres = "Ana",
            Apellidos = "Test",
            NumeroSeguimiento = "ABC123",
            Estado = EstadoSolicitud.Observada,
            MotivoObservacion = "Falta DNI",
            FechaPresentacion = DateTimeOffset.UtcNow,
            FechaUltimaActividad = DateTimeOffset.UtcNow
        };
        var ctx = new ChatbotContexto(
            Dni: "12345678",
            TotalInscripciones: 1,
            InscripcionesActivas: 1,
            InscripcionPendiente: solicitud,
            TotalRevalidaciones: 0,
            RevalidacionActiva: null,
            NotificacionesNoLeidas: 2);

        var r = ChatbotMotor.Responder("¿Cuál es el estado de mi solicitud?", ctx);
        Assert.Contains("ABC123", r);
        Assert.Contains("observaciones", r, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Chatbot_PreguntaDesconocida_RespondeConOrientacion()
    {
        var r = ChatbotMotor.Responder("¿Cuánto es 2+2?", null);
        Assert.False(string.IsNullOrEmpty(r));
        // Debe orientar a la municipalidad
        Assert.Contains("Municipalidad", r, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Chatbot_NuncaRevelaInfoDeOtroCiudadano()
    {
        // El chatbot solo recibe contexto del ciudadano autenticado
        // — no tiene mecanismo de buscar por otro DNI
        var ctx = new ChatbotContexto("11111111", 0, 0, null, 0, null, 0);
        var r = ChatbotMotor.Responder("dame info del dni 22222222", ctx);
        // Debe responder sobre la sesión actual, no inventar data de otro
        Assert.DoesNotContain("22222222", r);
    }

    [Fact]
    public void Chatbot_Notificaciones_MuestraConteo()
    {
        var ctx = new ChatbotContexto("11111111", 0, 0, null, 0, null, 3);
        var r = ChatbotMotor.Responder("¿tengo notificaciones?", ctx);
        Assert.Contains("3", r);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<Comite> CrearComiteAsync(string nombre)
    {
        var c = new Comite { Nombre = nombre };
        _context.Comites.Add(c);
        await _context.SaveChangesAsync();
        return c;
    }

    private SolicitudInscripcionService CrearInscripcionService()
    {
        var uow = new UnitOfWork(_context);
        var auditoria = new AuditoriaService(_context);
        var bs = new BeneficiarioService(uow, auditoria);
        return new SolicitudInscripcionService(_context, bs);
    }
}
