using System.Data;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Proyecto.Data;
using Proyecto.Modules.Beneficiarios.Entities;
using Proyecto.Modules.Staging.Entities;
using Proyecto.Modules.Staging.Interfaces;
using Proyecto.Modules.Staging.Models;

namespace Proyecto.Modules.Staging.Services;

public sealed partial class StagingService(
    AppDbContext context,
    IMemoryCache? memoryCache = null) : IStagingService
{
    private const string CachePrefix = "beneficiario:dni:";
    private const int LongitudMaximaArchivo = 5 * 1024 * 1024;
    private const int FilasMaximasArchivo = 5000;
    private const int FilasMaximasLote = 500;
    private const int TamanoPagina = 50;

    public IReadOnlyList<string> ValidarRegistro(RegistroStaging registro)
    {
        ArgumentNullException.ThrowIfNull(registro);
        var errores = new List<string>();
        if (registro.CantidadColumnas != registro.ColumnasEsperadas)
        {
            errores.Add("La fila no contiene la misma cantidad de columnas que el encabezado.");
        }

        if (string.IsNullOrWhiteSpace(registro.Dni)
            || !DniValido().IsMatch(registro.Dni))
        {
            errores.Add("El DNI debe ser numérico y contener exactamente 8 dígitos.");
        }

        ValidarCampo(registro.Nombres, "Nombres", 150, errores);
        ValidarCampo(registro.Apellidos, "Apellidos", 150, errores);
        ValidarCampo(registro.Direccion, "Dirección", 500, errores);
        ValidarCampo(registro.Comite, "Comité", 150, errores);

        return errores;
    }

    public async Task<LoteImportacion> CargarAsync(
        Stream archivo,
        string nombreArchivo,
        long longitud,
        string usuarioId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(archivo);
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        if (!string.Equals(Path.GetExtension(nombreArchivo), ".csv", StringComparison.OrdinalIgnoreCase))
        {
            throw new ImportacionCsvException("Solo se permiten archivos con extensión .csv.");
        }

        if (longitud == 0)
        {
            throw new ImportacionCsvException("El archivo CSV está vacío.");
        }

        if (longitud < 0 || longitud > LongitudMaximaArchivo)
        {
            throw new ImportacionCsvException("El archivo CSV debe pesar como máximo 5 MB.");
        }

        var bytes = await LeerArchivoLimitadoAsync(archivo, cancellationToken);
        var registros = ImportacionCsvParser.Parsear(bytes);
        if (registros.Count > FilasMaximasArchivo)
        {
            throw new ImportacionCsvException("El archivo no puede superar las 5 000 filas.");
        }

        var comites = await context.Comites.AsNoTracking()
            .Where(comite => comite.Activo)
            .Select(comite => new { comite.Id, comite.Nombre })
            .ToListAsync(cancellationToken);
        var comitesPorNombre = comites
            .GroupBy(
                comite => ImportacionTexto.NormalizarClave(Limpiar(comite.Nombre)),
                StringComparer.Ordinal)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.First().Id, StringComparer.Ordinal);
        var dniActivos = await context.Beneficiarios.AsNoTracking()
            .Where(beneficiario => beneficiario.Activo)
            .Select(beneficiario => beneficiario.Dni)
            .ToListAsync(cancellationToken);
        var dnisExistentes = dniActivos.ToHashSet(StringComparer.Ordinal);
        var conteoDni = registros
            .Where(registro => !string.IsNullOrWhiteSpace(registro.Dni))
            .GroupBy(registro => Limpiar(registro.Dni), StringComparer.Ordinal)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.Count(), StringComparer.Ordinal);

        var filas = new List<FilaImportacionStaging>(registros.Count);
        foreach (var registro in registros)
        {
            var dni = Limpiar(registro.Dni);
            var nombres = Limpiar(registro.Nombres);
            var apellidos = Limpiar(registro.Apellidos);
            var direccion = Limpiar(registro.Direccion);
            var nombreComite = Limpiar(registro.Comite);
            var normalizado = registro with
            {
                Dni = dni,
                Nombres = nombres,
                Apellidos = apellidos,
                Direccion = direccion,
                Comite = nombreComite
            };
            var errores = ValidarRegistro(normalizado).ToList();
            if (conteoDni.TryGetValue(dni, out var repeticiones) && repeticiones > 1)
            {
                errores.Add("El DNI está repetido dentro del archivo.");
            }
            if (dnisExistentes.Contains(dni))
            {
                errores.Add("El DNI ya tiene una inscripción activa.");
            }

            int? comiteId = null;
            if (!string.IsNullOrWhiteSpace(nombreComite))
            {
                if (comitesPorNombre.TryGetValue(
                        ImportacionTexto.NormalizarClave(nombreComite),
                        out var id))
                {
                    comiteId = id;
                }
                else
                {
                    errores.Add("El comité no existe o no está activo.");
                }
            }

            filas.Add(new FilaImportacionStaging
            {
                NumeroFila = registro.NumeroFila,
                Dni = dni,
                Nombres = nombres,
                Apellidos = apellidos,
                Direccion = direccion,
                Comite = nombreComite,
                ComiteId = comiteId,
                Estado = errores.Count == 0
                    ? EstadoFilaImportacion.Valida
                    : EstadoFilaImportacion.ConError,
                MotivoError = errores.Count == 0 ? null : string.Join(" ", errores)
            });
        }

        var lote = new LoteImportacion
        {
            UsuarioCargaId = usuarioId,
            FechaCargaUtc = DateTimeOffset.UtcNow,
            Estado = EstadoLoteImportacion.Cargado,
            TotalFilas = filas.Count,
            FilasValidas = filas.Count(fila => fila.Estado == EstadoFilaImportacion.Valida),
            FilasConError = filas.Count(fila => fila.Estado == EstadoFilaImportacion.ConError),
            Filas = filas
        };
        await context.LotesImportacion.AddAsync(lote, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return lote;
    }

    public async Task<IReadOnlyList<LoteImportacion>> ListarLotesAsync(
        CancellationToken cancellationToken = default) =>
        await context.LotesImportacion.AsNoTracking()
            .OrderByDescending(lote => lote.FechaCargaUtc)
            .ToListAsync(cancellationToken);

    public async Task<ImportacionLoteViewModel?> ObtenerRevisionAsync(
        int loteId,
        EstadoFilaImportacion? estado,
        int pagina,
        CancellationToken cancellationToken = default)
    {
        var lote = await context.LotesImportacion.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == loteId, cancellationToken);
        if (lote is null)
        {
            return null;
        }

        var consulta = context.FilasImportacionStaging.AsNoTracking()
            .Where(fila => fila.LoteImportacionId == loteId);
        if (estado.HasValue)
        {
            consulta = consulta.Where(fila => fila.Estado == estado.Value);
        }

        var total = await consulta.CountAsync(cancellationToken);
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(total / (double)TamanoPagina));
        pagina = Math.Clamp(pagina, 1, totalPaginas);
        var filas = await consulta
            .OrderBy(fila => fila.NumeroFila)
            .Skip((pagina - 1) * TamanoPagina)
            .Take(TamanoPagina)
            .ToListAsync(cancellationToken);

        return new ImportacionLoteViewModel
        {
            Lote = lote,
            Filas = filas,
            Estado = estado,
            Pagina = pagina,
            TotalPaginas = totalPaginas
        };
    }

    public async Task<ResultadoAprobacionImportacion> AprobarAsync(
        int loteId,
        string usuarioId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        await using var transaccion = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var lote = await context.LotesImportacion
            .SingleOrDefaultAsync(item => item.Id == loteId, cancellationToken);
        if (lote is null)
        {
            return ResultadoAprobacionImportacion.NoDisponible;
        }

        if (lote.Estado == EstadoLoteImportacion.Aprobado)
        {
            return new ResultadoAprobacionImportacion(
                false,
                true,
                lote.FilasValidas,
                lote.FilasConError);
        }

        if (lote.Estado != EstadoLoteImportacion.Cargado)
        {
            return ResultadoAprobacionImportacion.NoDisponible;
        }

        if (lote.FilasValidas > FilasMaximasLote)
        {
            throw new ImportacionCsvException(
                "Un lote aprobado no puede superar los 500 beneficiarios válidos.");
        }

        var filasValidas = await context.FilasImportacionStaging
            .Where(fila => fila.LoteImportacionId == loteId
                && fila.Estado == EstadoFilaImportacion.Valida)
            .OrderBy(fila => fila.NumeroFila)
            .ToListAsync(cancellationToken);
        if (filasValidas.Count != lote.FilasValidas
            || filasValidas.Any(fila => fila.ComiteId is null))
        {
            throw new ImportacionCsvException(
                "El staging del lote cambió y no se puede aprobar. No se importó ninguna fila.");
        }

        var dnis = filasValidas.Select(fila => fila.Dni).ToArray();
        var dnisActivos = await context.Beneficiarios
            .Where(beneficiario => beneficiario.Activo && dnis.Contains(beneficiario.Dni))
            .Select(beneficiario => beneficiario.Dni)
            .ToListAsync(cancellationToken);
        if (dnisActivos.Count > 0)
        {
            throw new ImportacionCsvException(
                $"El DNI {dnisActivos[0]} ahora tiene una inscripción activa. No se importó ninguna fila.");
        }

        var comiteIds = filasValidas.Select(fila => fila.ComiteId!.Value).Distinct().ToArray();
        var comitesInactivos = await context.Comites
            .Where(comite => comiteIds.Contains(comite.Id) && !comite.Activo)
            .Select(comite => comite.Id)
            .ToListAsync(cancellationToken);
        if (comitesInactivos.Count > 0)
        {
            throw new ImportacionCsvException(
                "Un comité del lote ya no está activo. No se importó ninguna fila.");
        }

        var ahora = DateTimeOffset.UtcNow;
        var beneficiarios = filasValidas.Select(fila => new Beneficiario
        {
            Dni = fila.Dni,
            Nombres = fila.Nombres,
            Apellidos = fila.Apellidos,
            Direccion = fila.Direccion,
            ComiteId = fila.ComiteId!.Value,
            FechaAltaUtc = ahora,
            Activo = true
        }).ToList();
        await context.Beneficiarios.AddRangeAsync(beneficiarios, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        var motivo = $"Importación de lote {loteId}";
        await context.HistorialCambios.AddRangeAsync(
            beneficiarios.Select(beneficiario => new HistorialCambio
            {
                BeneficiarioId = beneficiario.Id,
                UsuarioId = usuarioId,
                FechaUtc = ahora,
                Operacion = "Alta",
                Motivo = motivo
            }),
            cancellationToken);
        lote.Estado = EstadoLoteImportacion.Aprobado;
        lote.UsuarioAprobacionId = usuarioId;
        lote.FechaAprobacionUtc = ahora;
        await context.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
        foreach (var beneficiario in beneficiarios)
        {
            memoryCache?.Remove(CachePrefix + beneficiario.Dni);
        }

        return new ResultadoAprobacionImportacion(
            true,
            false,
            beneficiarios.Count,
            lote.FilasConError);
    }

    public async Task<bool> DescartarAsync(
        int loteId,
        string usuarioId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(usuarioId);
        await using var transaccion = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var lote = await context.LotesImportacion
            .SingleOrDefaultAsync(item => item.Id == loteId, cancellationToken);
        if (lote is null || lote.Estado != EstadoLoteImportacion.Cargado)
        {
            return false;
        }

        var filas = await context.FilasImportacionStaging
            .Where(fila => fila.LoteImportacionId == loteId)
            .ToListAsync(cancellationToken);
        context.FilasImportacionStaging.RemoveRange(filas);
        lote.Estado = EstadoLoteImportacion.Descartado;
        lote.UsuarioDescarteId = usuarioId;
        lote.FechaDescarteUtc = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
        return true;
    }

    private static async Task<byte[]> LeerArchivoLimitadoAsync(
        Stream archivo,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var fragmento = new byte[81920];
        while (true)
        {
            var leidos = await archivo.ReadAsync(fragmento, cancellationToken);
            if (leidos == 0)
            {
                return buffer.ToArray();
            }

            if (buffer.Length + leidos > LongitudMaximaArchivo)
            {
                throw new ImportacionCsvException("El archivo CSV debe pesar como máximo 5 MB.");
            }

            await buffer.WriteAsync(fragmento.AsMemory(0, leidos), cancellationToken);
        }
    }

    private static void ValidarCampo(
        string valor,
        string nombre,
        int longitudMaxima,
        ICollection<string> errores)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            errores.Add($"El campo {nombre} está vacío.");
        }
        else if (valor.Length > longitudMaxima)
        {
            errores.Add($"El campo {nombre} supera los {longitudMaxima} caracteres.");
        }
    }

    private static string Limpiar(string valor) =>
        ControlCharacters().Replace(valor, string.Empty).Trim();

    [GeneratedRegex(@"^[0-9]{8}$", RegexOptions.CultureInvariant)]
    private static partial Regex DniValido();

    [GeneratedRegex(@"\p{Cc}", RegexOptions.CultureInvariant)]
    private static partial Regex ControlCharacters();
}
