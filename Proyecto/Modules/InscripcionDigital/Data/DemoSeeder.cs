using Microsoft.EntityFrameworkCore;
using Proyecto.Data;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Services;

namespace Proyecto.Modules.InscripcionDigital.Data;

/// <summary>
/// Siembra datos de demostración para el módulo InscripcionDigital.
/// Solo se ejecuta en entorno Development.
/// Los DNI son ficticios (serie 90xxxxxx reservada para pruebas).
/// </summary>
public static class DemoSeeder
{
    public const string EnableDemoDataConfigurationKey = "Seeder:EnableDemoData";

    // DNI ficticios para la demostración — serie 90xxxxxx
    public const string DniInscripcionNueva        = "90000001"; // ciudadano sin padrón → puede inscribirse
    public const string DniInscripcionObservada    = "90000002"; // solicitud observada aguardando subsanación
    public const string DniInscripcionSubsanada    = "90000003"; // solicitud subsanada lista para aprobar
    public const string DniInscripcionAprobada     = "90000004"; // inscripción ya aprobada (en padrón)
    public const string DniInscripcionRechazada    = "90000005"; // solicitud rechazada
    public const string DniRevalidacionPresentada  = "90000006"; // beneficiario con solicitud de revalidación presentada
    public const string DniRevalidacionObservada   = "90000007"; // solicitud de revalidación observada
    public const string DniParaSimular             = "90000008"; // beneficiario para simular vencimiento en /Revalidacion

    public static async Task SeedAsync(IServiceProvider services, bool force = false)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var ahora = DateTimeOffset.UtcNow;

        var comite = await context.Comites
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException(
                "No existen comités. Ejecute primero DevelopmentDataSeeder.");

        var programa = await context.Programas
            .OrderBy(p => p.Id)
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException(
                "No existen programas. Ejecute primero DevelopmentDataSeeder.");

        var usuarioSistema = "sistema-demo";

        // Cada inscripción se crea de forma idempotente por DNI
        // ── 1. Solicitud Presentada (90000001) ──────────────────────────────
        await CrearInscripcion(context, DniInscripcionNueva, "Lucía", "Quispe Palomino",
            "987000001", "Av. Ayacucho 123", comite.Id, programa.Id,
            EstadoSolicitud.Presentada, ahora.AddHours(-2), usuarioSistema, null, null, null);

        // ── 2. Solicitud Observada (90000002) ───────────────────────────────
        await CrearInscripcion(context, DniInscripcionObservada, "Rosa", "Huamán Sulca",
            "987000002", "Jr. Libertad 456", comite.Id, programa.Id,
            EstadoSolicitud.Observada, ahora.AddDays(-3), "personal.prueba",
            "Documentos de identidad ilegibles. Adjuntar copia más clara del DNI.", null, null);

        // ── 3. Solicitud Subsanada (90000003) ───────────────────────────────
        await CrearInscripcion(context, DniInscripcionSubsanada, "Carmen", "Oré Huaytalla",
            "987000003", "Jr. Comercio 789", comite.Id, programa.Id,
            EstadoSolicitud.Subsanada, ahora.AddDays(-5), "personal.prueba",
            "Se solicitó acreditar domicilio.", null, null);

        // ── 4. Solicitud Aprobada (90000004) ────────────────────────────────
        var existeBen = await context.Beneficiarios
            .AnyAsync(b => b.Dni == DniInscripcionAprobada && b.Activo);
        int? benefAprobadoId = null;
        if (!existeBen)
        {
            var benAprobado = new Beneficiario
            {
                Dni = DniInscripcionAprobada,
                Nombres = "Julia",
                Apellidos = "Ayala Rojas",
                Direccion = "Barrio Santa Elena 10",
                ComiteId = comite.Id,
                Activo = true,
                FechaAltaUtc = ahora.AddDays(-7),
                Programas = [programa]
            };
            context.Beneficiarios.Add(benAprobado);
            await context.SaveChangesAsync();
            context.HistorialCambios.Add(new Proyecto.Modules.Beneficiarios.Entities.HistorialCambio
            {
                BeneficiarioId = benAprobado.Id,
                UsuarioId = usuarioSistema,
                FechaUtc = ahora.AddDays(-7),
                Operacion = "Alta",
                Motivo = "Alta por solicitud digital (demo)"
            });
            await context.SaveChangesAsync();
            benefAprobadoId = benAprobado.Id;
        }
        else
        {
            benefAprobadoId = (await context.Beneficiarios
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Dni == DniInscripcionAprobada && b.Activo))?.Id;
        }
        await CrearInscripcion(context, DniInscripcionAprobada, "Julia", "Ayala Rojas",
            "987000004", "Barrio Santa Elena 10", comite.Id, programa.Id,
            EstadoSolicitud.Aprobada, ahora.AddDays(-7), "personal.prueba",
            null, null, benefAprobadoId);

        // ── 5. Solicitud Rechazada (90000005) ───────────────────────────────
        await CrearInscripcion(context, DniInscripcionRechazada, "Elena", "Cárdenas Yucra",
            "987000005", "Pasaje Los Pinos 5", comite.Id, programa.Id,
            EstadoSolicitud.Rechazada, ahora.AddDays(-10), "personal.prueba",
            null, "DNI presentado no corresponde al titular de la solicitud.", null);

        // ── 6. Revalidación presentada (90000006) ───────────────────────────
        await SeedBeneficiarioYSolicitudRevalidacion(context, comite.Id, DniRevalidacionPresentada,
            "Ana", "Pillaca Llamocca", "987000006", ahora, programa,
            EstadoSolicitud.Presentada, usuarioSistema, null, null);

        // ── 7. Revalidación observada (90000007) ────────────────────────────
        await SeedBeneficiarioYSolicitudRevalidacion(context, comite.Id, DniRevalidacionObservada,
            "Teresa", "Pariona Sulca", "987000007", ahora, programa,
            EstadoSolicitud.Observada, "personal.prueba",
            "Debe adjuntar recibo de agua o luz del mes actual para acreditar domicilio vigente.", null);

        // ── 8. Beneficiaria para simular vencimiento (90000008) ─────────────
        var existeSimular = await context.Beneficiarios
            .AnyAsync(b => b.Dni == DniParaSimular && b.Activo);
        if (!existeSimular)
        {
            var benSimular = new Beneficiario
            {
                Dni = DniParaSimular,
                Nombres = "Noemí",
                Apellidos = "Chuchón Ochoa",
                Direccion = "Calle Real 200",
                ComiteId = comite.Id,
                Activo = true,
                FechaAltaUtc = ahora.AddMonths(-8),
                Programas = [programa]
            };
            context.Beneficiarios.Add(benSimular);
            await context.SaveChangesAsync();
            context.HistorialCambios.Add(new Proyecto.Modules.Beneficiarios.Entities.HistorialCambio
            {
                BeneficiarioId = benSimular.Id,
                UsuarioId = usuarioSistema,
                FechaUtc = ahora.AddMonths(-8),
                Operacion = "Alta",
                Motivo = "Alta para demo de revalidación"
            });
            await context.SaveChangesAsync();
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────────

    private static async Task CrearInscripcion(
        AppDbContext context,
        string dni, string nombres, string apellidos,
        string? telefono, string? direccion,
        int comiteId, int programaId,
        EstadoSolicitud estado,
        DateTimeOffset fechaPresentacion,
        string actorPrincipal,
        string? motivoObservacion,
        string? motivoRechazo,
        int? benefAprobadoId)
    {
        // Idempotente por DNI
        if (await context.SolicitudesInscripcion.AnyAsync(s => s.Dni == dni))
            return;

        var solicitud = new SolicitudInscripcion
        {
            Dni = dni,
            Nombres = nombres,
            Apellidos = apellidos,
            Telefono = telefono,
            Direccion = direccion,
            ComiteId = comiteId,
            ProgramaId = programaId,
            NumeroSeguimiento = BitacoraHelper.NumeroSeguimiento(),
            Estado = estado,
            OtpVerificado = true,
            FechaPresentacion = fechaPresentacion,
            FechaUltimaActividad = DateTimeOffset.UtcNow,
            MotivoObservacion = motivoObservacion,
            MotivoRechazo = motivoRechazo,
            BeneficiarioAprobadoId = benefAprobadoId,
            // UsuarioRevisionId apunta a AspNetUsers — solo setear si existe un usuario real
            UsuarioRevisionId = null
        };

        if (estado is EstadoSolicitud.Aprobada or EstadoSolicitud.Rechazada)
            solicitud.FechaResolucion = DateTimeOffset.UtcNow.AddHours(-1);

        context.SolicitudesInscripcion.Add(solicitud);
        await context.SaveChangesAsync();

        // Bitácora mínima
        BitacoraHelper.Registrar(context, TipoSolicitudBitacora.Inscripcion,
            solicitud.Id, null, EstadoSolicitud.Presentada,
            $"ciudadano:{dni}", TipoActorBitacora.Ciudadano,
            notas: "Presentación inicial (demo)");

        if (estado == EstadoSolicitud.Observada)
            BitacoraHelper.Registrar(context, TipoSolicitudBitacora.Inscripcion,
                solicitud.Id, EstadoSolicitud.Presentada, EstadoSolicitud.Observada,
                actorPrincipal, TipoActorBitacora.PersonalMunicipal,
                notas: motivoObservacion);

        if (estado == EstadoSolicitud.Subsanada)
        {
            BitacoraHelper.Registrar(context, TipoSolicitudBitacora.Inscripcion,
                solicitud.Id, EstadoSolicitud.Presentada, EstadoSolicitud.Observada,
                actorPrincipal, TipoActorBitacora.PersonalMunicipal,
                notas: "Documentos insuficientes (demo)");
            BitacoraHelper.Registrar(context, TipoSolicitudBitacora.Inscripcion,
                solicitud.Id, EstadoSolicitud.Observada, EstadoSolicitud.EnSubsanacion,
                $"ciudadano:{dni}", TipoActorBitacora.Ciudadano);
            BitacoraHelper.Registrar(context, TipoSolicitudBitacora.Inscripcion,
                solicitud.Id, EstadoSolicitud.EnSubsanacion, EstadoSolicitud.Subsanada,
                $"ciudadano:{dni}", TipoActorBitacora.Ciudadano,
                notas: "Subsanación completada (demo)");
        }

        if (estado == EstadoSolicitud.Aprobada)
            BitacoraHelper.Registrar(context, TipoSolicitudBitacora.Inscripcion,
                solicitud.Id, EstadoSolicitud.Presentada, EstadoSolicitud.Aprobada,
                actorPrincipal, TipoActorBitacora.PersonalMunicipal,
                notas: "Aprobación (demo)");

        if (estado == EstadoSolicitud.Rechazada)
            BitacoraHelper.Registrar(context, TipoSolicitudBitacora.Inscripcion,
                solicitud.Id, EstadoSolicitud.Presentada, EstadoSolicitud.Rechazada,
                actorPrincipal, TipoActorBitacora.PersonalMunicipal,
                notas: motivoRechazo);

        await context.SaveChangesAsync();
    }

    private static async Task SeedBeneficiarioYSolicitudRevalidacion(
        AppDbContext context,
        int comiteId, string dni, string nombres, string apellidos,
        string? telefono, DateTimeOffset ahora, Programa programa,
        EstadoSolicitud estado, string actorPrincipal,
        string? motivoObservacion, string? motivoRechazo)
    {
        // Crear beneficiario si no existe
        var beneficiario = await context.Beneficiarios
            .FirstOrDefaultAsync(b => b.Dni == dni && b.Activo);

        if (beneficiario is null)
        {
            beneficiario = new Beneficiario
            {
                Dni = dni,
                Nombres = nombres,
                Apellidos = apellidos,
                ComiteId = comiteId,
                Activo = true,
                FechaAltaUtc = ahora.AddMonths(-8),
                Programas = [programa]
            };
            context.Beneficiarios.Add(beneficiario);
            await context.SaveChangesAsync();
            context.HistorialCambios.Add(new Proyecto.Modules.Beneficiarios.Entities.HistorialCambio
            {
                BeneficiarioId = beneficiario.Id,
                UsuarioId = "sistema-demo",
                FechaUtc = ahora.AddMonths(-8),
                Operacion = "Alta",
                Motivo = "Alta para demo de revalidación"
            });
            await context.SaveChangesAsync();
        }

        // Solicitud de revalidación si no existe
        if (await context.SolicitudesRevalidacion.AnyAsync(s => s.Dni == dni))
            return;

        var solicitud = new SolicitudRevalidacion
        {
            BeneficiarioId = beneficiario.Id,
            Dni = dni,
            Telefono = telefono,
            NumeroSeguimiento = BitacoraHelper.NumeroSeguimiento(),
            Estado = estado,
            OtpVerificado = true,
            FechaPresentacion = ahora.AddDays(-2),
            FechaUltimaActividad = DateTimeOffset.UtcNow,
            MotivoObservacion = motivoObservacion,
            MotivoRechazo = motivoRechazo,
            // UsuarioRevisionId apunta a AspNetUsers — solo setear si existe un usuario real
            UsuarioRevisionId = null
        };

        context.SolicitudesRevalidacion.Add(solicitud);
        await context.SaveChangesAsync();

        BitacoraHelper.Registrar(context, TipoSolicitudBitacora.Revalidacion,
            solicitud.Id, null, EstadoSolicitud.Presentada,
            $"ciudadano:{dni}", TipoActorBitacora.Ciudadano, notas: "Presentación (demo)");

        if (estado == EstadoSolicitud.Observada)
            BitacoraHelper.Registrar(context, TipoSolicitudBitacora.Revalidacion,
                solicitud.Id, EstadoSolicitud.Presentada, EstadoSolicitud.Observada,
                actorPrincipal, TipoActorBitacora.PersonalMunicipal, notas: motivoObservacion);

        await context.SaveChangesAsync();
    }
}
