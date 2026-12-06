using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Duplicados.Entities;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.Notificaciones.Entities;
using Proyecto.Modules.Revalidacion.Entities;
using Proyecto.Modules.Staging.Entities;

namespace Proyecto.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Comite> Comites => Set<Comite>();
    public DbSet<Beneficiario> Beneficiarios => Set<Beneficiario>();
    public DbSet<RegistroOfflineBeneficiario> RegistrosOfflineBeneficiarios =>
        Set<RegistroOfflineBeneficiario>();
    public DbSet<Programa> Programas => Set<Programa>();
    public DbSet<HistorialCambio> HistorialCambios => Set<HistorialCambio>();
    public DbSet<RevalidacionBeneficiario> Revalidaciones => Set<RevalidacionBeneficiario>();
    public DbSet<AlertaDuplicado> AlertasDuplicados => Set<AlertaDuplicado>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<LoteImportacion> LotesImportacion => Set<LoteImportacion>();
    public DbSet<FilaImportacionStaging> FilasImportacionStaging => Set<FilaImportacionStaging>();
    public DbSet<SesionCiudadana> SesionesCiudadanas => Set<SesionCiudadana>();
    public DbSet<SolicitudInscripcion> SolicitudesInscripcion => Set<SolicitudInscripcion>();
    public DbSet<SolicitudRevalidacion> SolicitudesRevalidacion => Set<SolicitudRevalidacion>();
    public DbSet<DocumentoAdjunto> DocumentosAdjuntos => Set<DocumentoAdjunto>();
    public DbSet<BitacoraInscripcionDigital> BitacoraInscripcion => Set<BitacoraInscripcionDigital>();
    public DbSet<NotificacionCiudadano> NotificacionesCiudadano => Set<NotificacionCiudadano>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Comite>()
            .Property(comite => comite.Nombre)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<Comite>()
            .HasIndex(comite => comite.Nombre)
            .IsUnique();

        modelBuilder.Entity<Comite>()
            .Property(comite => comite.Activo)
            .HasDefaultValue(true);

        modelBuilder.Entity<Comite>()
            .Property(comite => comite.CreadoPorUsuarioId)
            .HasMaxLength(450);

        modelBuilder.Entity<Comite>()
            .Property(comite => comite.ActualizadoPorUsuarioId)
            .HasMaxLength(450);

        modelBuilder.Entity<ApplicationUser>()
            .Property(usuario => usuario.CreadoPorUsuarioId)
            .HasMaxLength(450);

        modelBuilder.Entity<ApplicationUser>()
            .Property(usuario => usuario.Activo)
            .HasDefaultValue(true);

        modelBuilder.Entity<ApplicationUser>()
            .Property(usuario => usuario.ActualizadoPorUsuarioId)
            .HasMaxLength(450);

        modelBuilder.Entity<AlertaDuplicado>()
            .Property(alerta => alerta.Dni)
            .HasMaxLength(8)
            .IsRequired();

        modelBuilder.Entity<AlertaDuplicado>()
            .Property(alerta => alerta.NombresSolicitados)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<AlertaDuplicado>()
            .Property(alerta => alerta.ApellidosSolicitados)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<AlertaDuplicado>()
            .Property(alerta => alerta.DireccionSolicitada)
            .HasMaxLength(500);

        modelBuilder.Entity<AlertaDuplicado>()
            .Property(alerta => alerta.UsuarioReportaId)
            .HasMaxLength(450)
            .IsRequired();

        modelBuilder.Entity<AlertaDuplicado>()
            .Property(alerta => alerta.ResueltaPorUsuarioId)
            .HasMaxLength(450);

        modelBuilder.Entity<AlertaDuplicado>()
            .HasIndex(alerta => new { alerta.Estado, alerta.CreadaUtc });

        modelBuilder.Entity<AlertaDuplicado>()
            .HasOne(alerta => alerta.BeneficiarioExistente)
            .WithMany()
            .HasForeignKey(alerta => alerta.BeneficiarioId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<AlertaDuplicado>()
            .HasOne(alerta => alerta.ComiteSolicitado)
            .WithMany()
            .HasForeignKey(alerta => alerta.ComiteSolicitadoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Beneficiario>()
            .Property(beneficiario => beneficiario.Dni)
            .HasMaxLength(8)
            .IsRequired();

        modelBuilder.Entity<Beneficiario>()
            .HasIndex(beneficiario => beneficiario.Dni)
            .IsUnique()
            .HasFilter("[Activo] = 1");

        modelBuilder.Entity<Beneficiario>()
            .Property(beneficiario => beneficiario.Nombres)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<Beneficiario>()
            .Property(beneficiario => beneficiario.Apellidos)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<Beneficiario>()
            .Property(beneficiario => beneficiario.FechaAltaUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        modelBuilder.Entity<RegistroOfflineBeneficiario>()
            .Property(registro => registro.UsuarioId)
            .HasMaxLength(450)
            .IsRequired();

        modelBuilder.Entity<RegistroOfflineBeneficiario>()
            .Property(registro => registro.HuellaContenido)
            .HasMaxLength(64)
            .IsRequired();

        modelBuilder.Entity<RegistroOfflineBeneficiario>()
            .HasIndex(registro => new { registro.UsuarioId, registro.IdLocal })
            .IsUnique();

        modelBuilder.Entity<RegistroOfflineBeneficiario>()
            .HasOne(registro => registro.Beneficiario)
            .WithMany()
            .HasForeignKey(registro => registro.BeneficiarioId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Programa>()
            .Property(programa => programa.Nombre)
            .HasMaxLength(150)
            .IsRequired();

        modelBuilder.Entity<HistorialCambio>()
            .Property(cambio => cambio.Motivo)
            .HasMaxLength(500)
            .IsRequired();

        modelBuilder.Entity<HistorialCambio>()
            .Property(cambio => cambio.Operacion)
            .HasMaxLength(50)
            .IsRequired();

        modelBuilder.Entity<Comite>()
            .HasMany(comite => comite.Beneficiarios)
            .WithOne(beneficiario => beneficiario.Comite)
            .HasForeignKey(beneficiario => beneficiario.ComiteId);

        modelBuilder.Entity<Comite>()
            .HasMany(comite => comite.Dirigentes)
            .WithOne(usuario => usuario.Comite)
            .HasForeignKey(usuario => usuario.ComiteId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Beneficiario>()
            .HasMany(beneficiario => beneficiario.Programas)
            .WithMany(programa => programa.Beneficiarios);

        modelBuilder.Entity<HistorialCambio>()
            .HasOne(cambio => cambio.Beneficiario)
            .WithMany(beneficiario => beneficiario.HistorialCambios)
            .HasForeignKey(cambio => cambio.BeneficiarioId);

        modelBuilder.Entity<RevalidacionBeneficiario>()
            .HasOne(revalidacion => revalidacion.Beneficiario)
            .WithMany()
            .HasForeignKey(revalidacion => revalidacion.BeneficiarioId);

        modelBuilder.Entity<RevalidacionBeneficiario>()
            .Property(revalidacion => revalidacion.UsuarioId)
            .HasMaxLength(450);

        modelBuilder.Entity<RevalidacionBeneficiario>()
            .HasIndex(revalidacion => revalidacion.BeneficiarioId)
            .IsUnique()
            .HasFilter("[Estado] = 0");

        modelBuilder.Entity<Notificacion>()
            .Property(notificacion => notificacion.Mensaje)
            .HasMaxLength(500)
            .IsRequired();

        modelBuilder.Entity<Notificacion>()
            .HasOne(notificacion => notificacion.Beneficiario)
            .WithMany()
            .HasForeignKey(notificacion => notificacion.BeneficiarioId);

        modelBuilder.Entity<Notificacion>()
            .HasOne(notificacion => notificacion.Revalidacion)
            .WithMany()
            .HasForeignKey(notificacion => notificacion.RevalidacionId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Notificacion>()
            .HasIndex(notificacion => notificacion.RevalidacionId)
            .IsUnique();

        modelBuilder.Entity<Notificacion>()
            .HasIndex(notificacion => notificacion.BeneficiarioActivoId)
            .IsUnique()
            .HasFilter("[BeneficiarioActivoId] IS NOT NULL");

        modelBuilder.Entity<Notificacion>()
            .HasIndex(notificacion => new { notificacion.Estado, notificacion.CreadaUtc });

        modelBuilder.Entity<LoteImportacion>()
            .Property(lote => lote.UsuarioCargaId)
            .HasMaxLength(450)
            .IsRequired();

        modelBuilder.Entity<LoteImportacion>()
            .Property(lote => lote.UsuarioAprobacionId)
            .HasMaxLength(450);

        modelBuilder.Entity<LoteImportacion>()
            .Property(lote => lote.UsuarioDescarteId)
            .HasMaxLength(450);

        modelBuilder.Entity<LoteImportacion>()
            .HasIndex(lote => new { lote.Estado, lote.FechaCargaUtc });

        modelBuilder.Entity<FilaImportacionStaging>()
            .Property(fila => fila.Dni)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        modelBuilder.Entity<FilaImportacionStaging>()
            .Property(fila => fila.Nombres)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        modelBuilder.Entity<FilaImportacionStaging>()
            .Property(fila => fila.Apellidos)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        modelBuilder.Entity<FilaImportacionStaging>()
            .Property(fila => fila.Direccion)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        modelBuilder.Entity<FilaImportacionStaging>()
            .Property(fila => fila.Comite)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        modelBuilder.Entity<FilaImportacionStaging>()
            .Property(fila => fila.MotivoError)
            .HasMaxLength(2000);

        modelBuilder.Entity<FilaImportacionStaging>()
            .HasIndex(fila => new { fila.LoteImportacionId, fila.NumeroFila })
            .IsUnique();

        modelBuilder.Entity<FilaImportacionStaging>()
            .HasOne(fila => fila.LoteImportacion)
            .WithMany(lote => lote.Filas)
            .HasForeignKey(fila => fila.LoteImportacionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<FilaImportacionStaging>()
            .HasOne<Comite>()
            .WithMany()
            .HasForeignKey(fila => fila.ComiteId)
            .OnDelete(DeleteBehavior.Restrict);

        // ── InscripcionDigital ──────────────────────────────────────────────

        modelBuilder.Entity<SesionCiudadana>()
            .HasIndex(s => s.Token)
            .IsUnique();
        modelBuilder.Entity<SesionCiudadana>()
            .Property(s => s.Dni).HasMaxLength(8).IsRequired();
        modelBuilder.Entity<SesionCiudadana>()
            .Property(s => s.OtpHash).HasMaxLength(128).IsRequired();
        modelBuilder.Entity<SesionCiudadana>()
            .Property(s => s.IpOrigen).HasMaxLength(45);
        modelBuilder.Entity<SesionCiudadana>()
            .Property(s => s.UserAgent).HasMaxLength(500);
        modelBuilder.Entity<SesionCiudadana>()
            .HasIndex(s => s.OtpExpiracion);

        modelBuilder.Entity<SolicitudInscripcion>()
            .Property(s => s.Dni).HasMaxLength(8).IsRequired();
        modelBuilder.Entity<SolicitudInscripcion>()
            .Property(s => s.Nombres).HasMaxLength(150).IsRequired();
        modelBuilder.Entity<SolicitudInscripcion>()
            .Property(s => s.Apellidos).HasMaxLength(150).IsRequired();
        modelBuilder.Entity<SolicitudInscripcion>()
            .Property(s => s.FechaNacimiento).HasMaxLength(20);
        modelBuilder.Entity<SolicitudInscripcion>()
            .Property(s => s.Telefono).HasMaxLength(20);
        modelBuilder.Entity<SolicitudInscripcion>()
            .Property(s => s.Direccion).HasMaxLength(500);
        modelBuilder.Entity<SolicitudInscripcion>()
            .Property(s => s.NumeroSeguimiento).HasMaxLength(20).IsRequired();
        modelBuilder.Entity<SolicitudInscripcion>()
            .HasIndex(s => s.NumeroSeguimiento).IsUnique();
        modelBuilder.Entity<SolicitudInscripcion>()
            .Property(s => s.UsuarioRevisionId).HasMaxLength(450);
        modelBuilder.Entity<SolicitudInscripcion>()
            .Property(s => s.MotivoObservacion).HasMaxLength(1000);
        modelBuilder.Entity<SolicitudInscripcion>()
            .Property(s => s.MotivoRechazo).HasMaxLength(1000);
        // índice único filtrado: solo un trámite activo por DNI
        modelBuilder.Entity<SolicitudInscripcion>()
            .HasIndex(s => s.Dni)
            .HasFilter("[Estado] IN (0, 1, 4, 5)")
            .IsUnique()
            .HasDatabaseName("UIX_SolicitudInscripcion_DniActiva");
        modelBuilder.Entity<SolicitudInscripcion>()
            .HasIndex(s => new { s.Estado, s.FechaPresentacion });
        modelBuilder.Entity<SolicitudInscripcion>()
            .HasOne(s => s.Comite).WithMany()
            .HasForeignKey(s => s.ComiteId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SolicitudInscripcion>()
            .HasOne(s => s.Programa).WithMany()
            .HasForeignKey(s => s.ProgramaId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SolicitudInscripcion>()
            .HasOne(s => s.UsuarioRevision).WithMany()
            .HasForeignKey(s => s.UsuarioRevisionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SolicitudInscripcion>()
            .HasOne(s => s.BeneficiarioAprobado).WithMany()
            .HasForeignKey(s => s.BeneficiarioAprobadoId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SolicitudRevalidacion>()
            .Property(s => s.Dni).HasMaxLength(8).IsRequired();
        modelBuilder.Entity<SolicitudRevalidacion>()
            .Property(s => s.Telefono).HasMaxLength(20);
        modelBuilder.Entity<SolicitudRevalidacion>()
            .Property(s => s.DatosActualizados).HasMaxLength(4000);
        modelBuilder.Entity<SolicitudRevalidacion>()
            .Property(s => s.NumeroSeguimiento).HasMaxLength(20).IsRequired();
        modelBuilder.Entity<SolicitudRevalidacion>()
            .HasIndex(s => s.NumeroSeguimiento).IsUnique();
        modelBuilder.Entity<SolicitudRevalidacion>()
            .Property(s => s.UsuarioRevisionId).HasMaxLength(450);
        modelBuilder.Entity<SolicitudRevalidacion>()
            .Property(s => s.MotivoObservacion).HasMaxLength(1000);
        modelBuilder.Entity<SolicitudRevalidacion>()
            .Property(s => s.MotivoRechazo).HasMaxLength(1000);
        // índice único filtrado: solo un trámite activo por beneficiario
        modelBuilder.Entity<SolicitudRevalidacion>()
            .HasIndex(s => s.BeneficiarioId)
            .HasFilter("[Estado] IN (0, 1, 4, 5)")
            .IsUnique()
            .HasDatabaseName("UIX_SolicitudRevalidacion_BeneficiarioActivo");
        modelBuilder.Entity<SolicitudRevalidacion>()
            .HasIndex(s => new { s.Estado, s.FechaPresentacion });
        modelBuilder.Entity<SolicitudRevalidacion>()
            .HasOne(s => s.Beneficiario).WithMany()
            .HasForeignKey(s => s.BeneficiarioId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SolicitudRevalidacion>()
            .HasOne(s => s.UsuarioRevision).WithMany()
            .HasForeignKey(s => s.UsuarioRevisionId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DocumentoAdjunto>()
            .Property(d => d.TipoDocumento).HasMaxLength(50).IsRequired();
        modelBuilder.Entity<DocumentoAdjunto>()
            .Property(d => d.NombreOriginal).HasMaxLength(255).IsRequired();
        modelBuilder.Entity<DocumentoAdjunto>()
            .Property(d => d.NombreEnDisco).HasMaxLength(36).IsRequired();
        modelBuilder.Entity<DocumentoAdjunto>()
            .Property(d => d.RutaRelativa).HasMaxLength(500).IsRequired();
        modelBuilder.Entity<DocumentoAdjunto>()
            .Property(d => d.TipoContenido).HasMaxLength(100).IsRequired();
        modelBuilder.Entity<DocumentoAdjunto>()
            .Property(d => d.IpCarga).HasMaxLength(45);
        modelBuilder.Entity<DocumentoAdjunto>()
            .HasOne(d => d.SolicitudInscripcion).WithMany(s => s.Documentos)
            .HasForeignKey(d => d.SolicitudInscripcionId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<DocumentoAdjunto>()
            .HasOne(d => d.SolicitudRevalidacion).WithMany(s => s.Documentos)
            .HasForeignKey(d => d.SolicitudRevalidacionId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<DocumentoAdjunto>()
            .HasOne(d => d.DocumentoReemplazado).WithMany()
            .HasForeignKey(d => d.DocumentoReemplazadoId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<DocumentoAdjunto>()
            .HasIndex(d => d.SolicitudInscripcionId)
            .HasFilter("[SolicitudInscripcionId] IS NOT NULL");
        modelBuilder.Entity<DocumentoAdjunto>()
            .HasIndex(d => d.SolicitudRevalidacionId)
            .HasFilter("[SolicitudRevalidacionId] IS NOT NULL");
        modelBuilder.Entity<DocumentoAdjunto>()
            .ToTable(tb => tb.HasCheckConstraint(
                "CK_DocumentoAdjunto_UnaFK",
                "([SolicitudInscripcionId] IS NOT NULL AND [SolicitudRevalidacionId] IS NULL) " +
                "OR ([SolicitudInscripcionId] IS NULL AND [SolicitudRevalidacionId] IS NOT NULL)"));

        modelBuilder.Entity<BitacoraInscripcionDigital>()
            .Property(b => b.Actor).HasMaxLength(450).IsRequired();
        modelBuilder.Entity<BitacoraInscripcionDigital>()
            .Property(b => b.IpOrigen).HasMaxLength(45);
        modelBuilder.Entity<BitacoraInscripcionDigital>()
            .Property(b => b.Notas).HasMaxLength(1000);
        modelBuilder.Entity<BitacoraInscripcionDigital>()
            .HasIndex(b => new { b.TipoSolicitud, b.SolicitudId, b.FechaUtc });

        modelBuilder.Entity<NotificacionCiudadano>()
            .Property(n => n.Dni).HasMaxLength(8).IsRequired();
        modelBuilder.Entity<NotificacionCiudadano>()
            .Property(n => n.Titulo).HasMaxLength(200).IsRequired();
        modelBuilder.Entity<NotificacionCiudadano>()
            .Property(n => n.Mensaje).HasMaxLength(1000).IsRequired();
        modelBuilder.Entity<NotificacionCiudadano>()
            .Property(n => n.NumeroSeguimiento).HasMaxLength(20);
        // Bandeja del ciudadano: listar por DNI, primero las no leídas y más recientes
        modelBuilder.Entity<NotificacionCiudadano>()
            .HasIndex(n => new { n.Dni, n.Leida, n.FechaCreacionUtc });
        // Evitar duplicados del mismo evento sobre el mismo trámite
        modelBuilder.Entity<NotificacionCiudadano>()
            .HasIndex(n => new { n.Dni, n.Tipo, n.NumeroSeguimiento })
            .IsUnique()
            .HasFilter("[NumeroSeguimiento] IS NOT NULL");
    }
}
