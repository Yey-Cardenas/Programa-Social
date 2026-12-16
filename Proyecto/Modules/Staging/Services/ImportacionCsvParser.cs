using System.Text;
using Proyecto.Modules.Staging.Entities;

namespace Proyecto.Modules.Staging.Services;

internal static class ImportacionCsvParser
{
    private static readonly string[] ColumnasRequeridas =
    [
        "dni",
        "nombres",
        "apellidos",
        "comite"
    ];

    private static readonly string[] ColumnasPermitidas =
    [
        "dni",
        "nombres",
        "apellidos",
        "comite",
        "direccion"
    ];

    public static IReadOnlyList<RegistroStaging> Parsear(byte[] contenido)
    {
        if (contenido.Length == 0)
        {
            throw new ImportacionCsvException("El archivo CSV está vacío.");
        }

        string texto;
        try
        {
            texto = new UTF8Encoding(false, true).GetString(contenido);
        }
        catch (DecoderFallbackException)
        {
            throw new ImportacionCsvException("El archivo debe estar codificado en UTF-8.");
        }

        if (texto.Length > 0 && texto[0] == '\uFEFF')
        {
            texto = texto[1..];
        }

        if (string.IsNullOrWhiteSpace(texto))
        {
            throw new ImportacionCsvException("El archivo CSV está vacío.");
        }

        var (registros, indices) = SeleccionarFormato(texto);
        var filas = new List<RegistroStaging>();
        for (var index = 1; index < registros.Count; index++)
        {
            var registro = registros[index];
            if (registro.Length == 1 && string.IsNullOrWhiteSpace(registro[0]))
            {
                continue;
            }

            if (filas.Count >= 5000)
            {
                throw new ImportacionCsvException("El archivo no puede superar las 5 000 filas.");
            }

            string Valor(string nombre)
            {
                return indices.TryGetValue(nombre, out var columna)
                    && columna < registro.Length
                    ? registro[columna]
                    : string.Empty;
            }

            filas.Add(new RegistroStaging(
                index + 1,
                registro.Length,
                registros[0].Length,
                Valor("dni"),
                Valor("nombres"),
                Valor("apellidos"),
                Valor("direccion"),
                Valor("comite")));
        }

        if (filas.Count == 0)
        {
            throw new ImportacionCsvException(
                "No se encontraron filas de datos debajo de los encabezados del CSV.");
        }

        return filas;
    }

    private static (List<string[]> Registros, Dictionary<string, int> Indices)
        SeleccionarFormato(string texto)
    {
        ImportacionCsvException? errorFormato = null;
        foreach (var separador in new[] { ',', ';' })
        {
            List<string[]> registros;
            try
            {
                registros = ParsearRegistros(texto, separador);
            }
            catch (ImportacionCsvException exception)
            {
                errorFormato = exception;
                continue;
            }

            if (registros.Count == 0)
            {
                continue;
            }

            var indices = new Dictionary<string, int>(StringComparer.Ordinal);
            var encabezadosValidos = true;

            for (var index = 0; index < registros[0].Length; index++)
            {
                var nombre = ImportacionTexto.NormalizarClave(registros[0][index]);

                if (!ColumnasPermitidas.Contains(nombre, StringComparer.Ordinal)
                    || !indices.TryAdd(nombre, index))
                {
                    encabezadosValidos = false;
                    break;
                }
            }

            if (encabezadosValidos
                && registros[0].Length >= ColumnasRequeridas.Length
                && registros[0].Length <= ColumnasPermitidas.Length
                && ColumnasRequeridas.All(indices.ContainsKey))
            {
                return (registros, indices);
            }
        }

        if (errorFormato is not null)
        {
            throw new ImportacionCsvException(
                $"El formato CSV es inválido: {errorFormato.Message}");
        }

        throw new ImportacionCsvException(
            "Encabezados no reconocidos. Se requieren DNI, Nombres, Apellidos y Comité. Dirección es opcional.");
    }

    private static List<string[]> ParsearRegistros(string texto, char separador)
    {
        var registros = new List<string[]>();
        var campos = new List<string>();
        var campo = new StringBuilder();
        var entreComillas = false;
        var comillaCerrada = false;
        var registroTocado = false;

        for (var index = 0; index < texto.Length; index++)
        {
            var caracter = texto[index];
            if (entreComillas)
            {
                if (caracter == '"')
                {
                    if (index + 1 < texto.Length && texto[index + 1] == '"')
                    {
                        campo.Append('"');
                        index++;
                    }
                    else
                    {
                        entreComillas = false;
                        comillaCerrada = true;
                    }
                }
                else
                {
                    campo.Append(caracter);
                }

                continue;
            }

            if (comillaCerrada && !char.IsWhiteSpace(caracter)
                && caracter != separador && caracter != '\r' && caracter != '\n')
            {
                throw new ImportacionCsvException("El archivo contiene comillas CSV mal formadas.");
            }

            if (!comillaCerrada && caracter == '"')
            {
                if (campo.Length != 0)
                {
                    throw new ImportacionCsvException("El archivo contiene comillas CSV mal formadas.");
                }

                entreComillas = true;
                registroTocado = true;
            }
            else if (caracter == separador)
            {
                campos.Add(campo.ToString());
                campo.Clear();
                comillaCerrada = false;
                registroTocado = true;
            }
            else if (caracter is '\r' or '\n')
            {
                if (caracter == '\r' && index + 1 < texto.Length && texto[index + 1] == '\n')
                {
                    index++;
                }

                AgregarRegistro();
            }
            else if (!comillaCerrada)
            {
                campo.Append(caracter);
                registroTocado = true;
            }
        }

        if (entreComillas)
        {
            throw new ImportacionCsvException("El archivo contiene comillas CSV mal formadas.");
        }

        if (registroTocado || campos.Count > 0 || campo.Length > 0)
        {
            AgregarRegistro();
        }

        return registros;

        void AgregarRegistro()
        {
            campos.Add(campo.ToString());
            if (registroTocado || campos.Any(valor => valor.Length > 0))
            {
                registros.Add(campos.ToArray());
            }

            campos.Clear();
            campo.Clear();
            comillaCerrada = false;
            registroTocado = false;
        }
    }

}
