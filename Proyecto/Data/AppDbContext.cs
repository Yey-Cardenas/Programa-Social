using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Proyecto.Modules.Autenticacion.Entities;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Duplicados.Entities;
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
    }
}
