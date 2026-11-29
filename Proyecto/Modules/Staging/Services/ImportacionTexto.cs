using System.Globalization;
using System.Text;

namespace Proyecto.Modules.Staging.Services;

internal static class ImportacionTexto
{
    public static string NormalizarClave(string valor)
    {
        var descompuesto = valor.Trim().Normalize(NormalizationForm.FormD);
        var sinAcentos = new StringBuilder(descompuesto.Length);
        foreach (var caracter in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
            {
                sinAcentos.Append(caracter);
            }
        }

        return sinAcentos.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }
}
