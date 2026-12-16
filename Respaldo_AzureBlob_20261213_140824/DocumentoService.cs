using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Proyecto.Data;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Interfaces;

namespace Proyecto.Modules.InscripcionDigital.Services;

public sealed class DocumentoService(
    AppDbContext context,
    IConfiguration configuration) : IDocumentoService
{
    private static readonly (byte[] Magic, string Mime)[] TiposPermitidos =
    [
        (new byte[] { 0x25, 0x50, 0x44, 0x46 }, "application/pdf"),        // %PDF
        (new byte[] { 0xFF, 0xD8, 0xFF },        "image/jpeg"),             // JPEG
        (new byte[] { 0x89, 0x50, 0x4E, 0x47 }, "image/png")               // PNG
    ];

    /// <summary>
    /// Ruta base para almacenamiento de documentos.
    /// Si está vacía en appsettings.json (producción sin configurar), usa una carpeta
    /// temporal como fallback seguro. En producción debe configurarse explícitamente
    /// fuera del árbol de publicación web (p.ej. D:\ProgramaSocialDocs o /var/programasocial/docs).
    /// </summary>
    private string RutaBase => string.IsNullOrWhiteSpace(configuration["Documentos:RutaBase"])
        ? Path.Combine(Path.GetTempPath(), "programas-sociales-docs")
        : configuration["Documentos:RutaBase"]!;

    private long TamanioMaximo =>
        configuration.GetValue("Documentos:TamanioMaximoMb", 5L) * 1024 * 1024;

    private int MaxPorSolicitud =>
        configuration.GetValue("Documentos:MaxPorSolicitud", 5);

    public async Task<DocumentoAdjunto> GuardarAsync(
        Stream contenido,
        string nombreOriginal,
        long tamanioBytes,
        string tipoDocumento,
        int? solicitudInscripcionId,
        int? solicitudRevalidacionId,
        string? ip,
        CancellationToken ct = default)
    {
        if (solicitudInscripcionId is null == (solicitudRevalidacionId is null))
            throw new ArgumentException("Exactamente una FK de solicitud debe tener valor.");
        if (tamanioBytes <= 0 || tamanioBytes > TamanioMaximo)
            throw new InvalidOperationException(
                $"El archivo debe pesar entre 1 byte y {TamanioMaximo / 1024 / 1024} MB.");

        // Validar límite por solicitud
        var existentes = solicitudInscripcionId.HasValue
            ? await context.DocumentosAdjuntos.CountAsync(
                d => d.SolicitudInscripcionId == solicitudInscripcionId
                    && d.Estado != EstadoDocumento.Reemplazado, ct)
            : await context.DocumentosAdjuntos.CountAsync(
                d => d.SolicitudRevalidacionId == solicitudRevalidacionId
                    && d.Estado != EstadoDocumento.Reemplazado, ct);

        if (existentes >= MaxPorSolicitud)
            throw new InvalidOperationException(
                $"No puede adjuntar más de {MaxPorSolicitud} documentos por solicitud.");

        // Leer encabezado y validar magic numbers
        var cabecera = new byte[8];
        var leidos = await contenido.ReadAsync(cabecera, ct);
        contenido.Seek(0, SeekOrigin.Begin);

        var mime = DetectarMime(cabecera, leidos)
            ?? throw new InvalidOperationException(
                "El tipo de archivo no está permitido. Use PDF, JPEG o PNG.");

        // Determinar carpeta y guardar
        var carpeta = solicitudInscripcionId.HasValue
            ? Path.Combine(RutaBase, "inscripciones", solicitudInscripcionId.ToString()!)
            : Path.Combine(RutaBase, "revalidaciones", solicitudRevalidacionId.ToString()!);

        Directory.CreateDirectory(carpeta);
        var uuid = Guid.NewGuid().ToString("N");
        var rutaFisica = Path.Combine(carpeta, uuid + ".bin");
        var rutaRelativa = solicitudInscripcionId.HasValue
            ? $"inscripciones/{solicitudInscripcionId}/{uuid}.bin"
            : $"revalidaciones/{solicitudRevalidacionId}/{uuid}.bin";

        await using (var archivo = File.Create(rutaFisica))
            await contenido.CopyToAsync(archivo, ct);

        var doc = new DocumentoAdjunto
        {
            SolicitudInscripcionId = solicitudInscripcionId,
            SolicitudRevalidacionId = solicitudRevalidacionId,
            TipoDocumento = tipoDocumento,
            NombreOriginal = Path.GetFileName(nombreOriginal),
            NombreEnDisco = uuid,
            RutaRelativa = rutaRelativa,
            TipoContenido = mime,
            TamanioBytes = tamanioBytes,
            CargadoUtc = DateTimeOffset.UtcNow,
            IpCarga = ip
        };

        context.DocumentosAdjuntos.Add(doc);
        await context.SaveChangesAsync(ct);
        return doc;
    }

    public async Task<DocumentoAdjunto> ReemplazarAsync(
        Stream contenido,
        string nombreOriginal,
        long tamanioBytes,
        string tipoDocumento,
        int documentoAReemplazarId,
        string? ip,
        CancellationToken ct = default)
    {
        var anterior = await context.DocumentosAdjuntos
            .FirstOrDefaultAsync(d => d.Id == documentoAReemplazarId, ct)
            ?? throw new InvalidOperationException("El documento a reemplazar no existe.");

        if (anterior.Estado != EstadoDocumento.Rechazado)
            throw new InvalidOperationException(
                "Solo se puede reemplazar un documento marcado como rechazado.");

        // Marcar el anterior como Reemplazado primero, para liberar el cupo
        // de documentos por solicitud y conservar la cadena de reemplazos.
        anterior.Estado = EstadoDocumento.Reemplazado;
        await context.SaveChangesAsync(ct);

        var nuevo = await GuardarAsync(
            contenido, nombreOriginal, tamanioBytes, tipoDocumento,
            anterior.SolicitudInscripcionId, anterior.SolicitudRevalidacionId, ip, ct);

        nuevo.DocumentoReemplazadoId = anterior.Id;
        await context.SaveChangesAsync(ct);
        return nuevo;
    }

    public async Task<bool> CambiarEstadoAsync(
        int documentoId, EstadoDocumento estado, string usuarioId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        if (estado is not (EstadoDocumento.Aceptado or EstadoDocumento.Rechazado))
            return false;

        var doc = await context.DocumentosAdjuntos
            .FirstOrDefaultAsync(d => d.Id == documentoId, ct);
        if (doc is null || doc.Estado is not EstadoDocumento.Cargado)
            return false;

        doc.Estado = estado;
        await context.SaveChangesAsync(ct);
        return true;
    }

    public async Task<(Stream Contenido, string TipoContenido, string NombreOriginal)?> ObtenerAsync(
        int documentoId, CancellationToken ct = default)
    {
        var doc = await context.DocumentosAdjuntos
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentoId, ct);

        if (doc is null) return null;

        var rutaFisica = Path.Combine(RutaBase, doc.RutaRelativa.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(rutaFisica)) return null;

        var stream = File.OpenRead(rutaFisica);
        return (stream, doc.TipoContenido, doc.NombreOriginal);
    }

    public async Task EliminarAsync(int documentoId, CancellationToken ct = default)
    {
        var doc = await context.DocumentosAdjuntos
            .FirstOrDefaultAsync(d => d.Id == documentoId, ct);
        if (doc is null) return;

        var rutaFisica = Path.Combine(RutaBase, doc.RutaRelativa.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(rutaFisica)) File.Delete(rutaFisica);

        context.DocumentosAdjuntos.Remove(doc);
        await context.SaveChangesAsync(ct);
    }

    private static string? DetectarMime(byte[] cabecera, int leidos)
    {
        foreach (var (magic, mime) in TiposPermitidos)
        {
            if (leidos >= magic.Length && cabecera.Take(magic.Length).SequenceEqual(magic))
                return mime;
        }
        return null;
    }
}
