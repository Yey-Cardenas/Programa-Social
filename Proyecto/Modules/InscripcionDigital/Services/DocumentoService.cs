using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Proyecto.Data;
using Proyecto.Modules.InscripcionDigital.Entities;
using Proyecto.Modules.InscripcionDigital.Interfaces;

namespace Proyecto.Modules.InscripcionDigital.Services;

public sealed class DocumentoService : IDocumentoService
{
    private static readonly (byte[] Magic, string Mime)[] TiposPermitidos =
    [
        (new byte[] { 0x25, 0x50, 0x44, 0x46 }, "application/pdf"),
        (new byte[] { 0xFF, 0xD8, 0xFF }, "image/jpeg"),
        (new byte[] { 0x89, 0x50, 0x4E, 0x47 }, "image/png")
    ];

    private readonly AppDbContext context;
    private readonly IConfiguration configuration;
    private readonly BlobServiceClient? blobServiceClient;
    private readonly BlobContainerClient? blobContainerClient;

    // Constructor conservado para las pruebas existentes.
    public DocumentoService(AppDbContext context, IConfiguration configuration)
        : this(context, configuration, null)
    {
    }

    // Constructor utilizado por Azure en producción.
    public DocumentoService(
        AppDbContext context,
        IConfiguration configuration,
        BlobServiceClient? blobServiceClient)
    {
        this.context = context;
        this.configuration = configuration;
        this.blobServiceClient = blobServiceClient;

        if (UsaAzureBlob)
        {
            if (blobServiceClient is null)
                throw new InvalidOperationException(
                    "Azure Blob está configurado, pero BlobServiceClient no está registrado.");

            var nombreContenedor = configuration["Documentos:Contenedor"];

            if (string.IsNullOrWhiteSpace(nombreContenedor))
                throw new InvalidOperationException(
                    "Falta configurar Documentos:Contenedor.");

            blobContainerClient =
                blobServiceClient.GetBlobContainerClient(nombreContenedor);
        }
    }

    private bool UsaAzureBlob =>
        string.Equals(
            configuration["Documentos:Proveedor"],
            "AzureBlob",
            StringComparison.OrdinalIgnoreCase);

    private string RutaBase =>
        string.IsNullOrWhiteSpace(configuration["Documentos:RutaBase"])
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
            throw new ArgumentException(
                "Exactamente una FK de solicitud debe tener valor.");

        if (tamanioBytes <= 0 || tamanioBytes > TamanioMaximo)
            throw new InvalidOperationException(
                $"El archivo debe pesar entre 1 byte y {TamanioMaximo / 1024 / 1024} MB.");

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

        // Copiar con límite de tamaño y validar el contenido real.
        await using var buffer = new MemoryStream();
        var bloque = new byte[81920];
        long total = 0;

        int leidos;
        while ((leidos = await contenido.ReadAsync(bloque.AsMemory(), ct)) > 0)
        {
            total += leidos;

            if (total > TamanioMaximo)
                throw new InvalidOperationException(
                    "El archivo supera el tamaño máximo permitido.");

            await buffer.WriteAsync(bloque.AsMemory(0, leidos), ct);
        }

        if (total != tamanioBytes)
            throw new InvalidOperationException(
                "El tamaño real del archivo no coincide con el tamaño declarado.");

        var bytes = buffer.ToArray();
        var cabecera = bytes.Take(8).ToArray();

        var mime = DetectarMime(cabecera, cabecera.Length)
            ?? throw new InvalidOperationException(
                "El tipo de archivo no está permitido. Use PDF, JPEG o PNG.");

        var uuid = Guid.NewGuid().ToString("N");

        var rutaRelativa = solicitudInscripcionId.HasValue
            ? $"inscripciones/{solicitudInscripcionId}/{uuid}.bin"
            : $"revalidaciones/{solicitudRevalidacionId}/{uuid}.bin";

        var doc = new DocumentoAdjunto
        {
            SolicitudInscripcionId = solicitudInscripcionId,
            SolicitudRevalidacionId = solicitudRevalidacionId,
            TipoDocumento = tipoDocumento,
            NombreOriginal = Path.GetFileName(nombreOriginal),
            NombreEnDisco = uuid,
            RutaRelativa = rutaRelativa,
            TipoContenido = mime,
            TamanioBytes = total,
            CargadoUtc = DateTimeOffset.UtcNow,
            IpCarga = ip
        };

        buffer.Position = 0;

        if (UsaAzureBlob)
        {
            var blob = blobContainerClient!.GetBlobClient(rutaRelativa);

            await blob.UploadAsync(
                buffer,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders
                    {
                        ContentType = mime
                    }
                },
                ct);
        }
        else
        {
            var rutaFisica = ObtenerRutaLocal(rutaRelativa);
            Directory.CreateDirectory(Path.GetDirectoryName(rutaFisica)!);

            await using var archivo = File.Create(rutaFisica);
            await buffer.CopyToAsync(archivo, ct);
        }

        try
        {
            context.DocumentosAdjuntos.Add(doc);
            await context.SaveChangesAsync(ct);
            return doc;
        }
        catch
        {
            // Evitar archivos huérfanos si falla el registro en la base de datos.
            if (UsaAzureBlob)
            {
                await blobContainerClient!
                    .GetBlobClient(rutaRelativa)
                    .DeleteIfExistsAsync(cancellationToken: ct);
            }
            else
            {
                var rutaFisica = ObtenerRutaLocal(rutaRelativa);
                if (File.Exists(rutaFisica))
                    File.Delete(rutaFisica);
            }

            throw;
        }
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
            ?? throw new InvalidOperationException(
                "El documento a reemplazar no existe.");

        if (anterior.Estado != EstadoDocumento.Rechazado)
            throw new InvalidOperationException(
                "Solo se puede reemplazar un documento marcado como rechazado.");

        anterior.Estado = EstadoDocumento.Reemplazado;
        await context.SaveChangesAsync(ct);

        var nuevo = await GuardarAsync(
            contenido,
            nombreOriginal,
            tamanioBytes,
            tipoDocumento,
            anterior.SolicitudInscripcionId,
            anterior.SolicitudRevalidacionId,
            ip,
            ct);

        nuevo.DocumentoReemplazadoId = anterior.Id;
        await context.SaveChangesAsync(ct);

        return nuevo;
    }

    public async Task<bool> CambiarEstadoAsync(
        int documentoId,
        EstadoDocumento estado,
        string usuarioId,
        CancellationToken ct = default)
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
        int documentoId,
        CancellationToken ct = default)
    {
        var doc = await context.DocumentosAdjuntos
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentoId, ct);

        if (doc is null)
            return null;

        if (UsaAzureBlob)
        {
            var blob = blobContainerClient!.GetBlobClient(doc.RutaRelativa);

            var existe = await blob.ExistsAsync(ct);
            if (!existe.Value)
                return null;

            var memoria = new MemoryStream();
            await blob.DownloadToAsync(memoria, ct);
            memoria.Position = 0;

            return (memoria, doc.TipoContenido, doc.NombreOriginal);
        }

        var rutaFisica = ObtenerRutaLocal(doc.RutaRelativa);

        if (!File.Exists(rutaFisica))
            return null;

        return (
            File.OpenRead(rutaFisica),
            doc.TipoContenido,
            doc.NombreOriginal);
    }

    public async Task EliminarAsync(
        int documentoId,
        CancellationToken ct = default)
    {
        var doc = await context.DocumentosAdjuntos
            .FirstOrDefaultAsync(d => d.Id == documentoId, ct);

        if (doc is null)
            return;

        if (UsaAzureBlob)
        {
            await blobContainerClient!
                .GetBlobClient(doc.RutaRelativa)
                .DeleteIfExistsAsync(cancellationToken: ct);
        }
        else
        {
            var rutaFisica = ObtenerRutaLocal(doc.RutaRelativa);

            if (File.Exists(rutaFisica))
                File.Delete(rutaFisica);
        }

        context.DocumentosAdjuntos.Remove(doc);
        await context.SaveChangesAsync(ct);
    }

    private string ObtenerRutaLocal(string rutaRelativa)
    {
        var raiz = Path.GetFullPath(RutaBase);
        var ruta = Path.GetFullPath(
            Path.Combine(
                raiz,
                rutaRelativa.Replace('/', Path.DirectorySeparatorChar)));

        var prefijo = raiz.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!ruta.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "La ruta del documento no es válida.");

        return ruta;
    }

    private static string? DetectarMime(byte[] cabecera, int leidos)
    {
        foreach (var (magic, mime) in TiposPermitidos)
        {
            if (leidos >= magic.Length &&
                cabecera.Take(magic.Length).SequenceEqual(magic))
                return mime;
        }

        return null;
    }
}
