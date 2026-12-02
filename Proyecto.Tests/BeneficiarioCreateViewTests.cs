using Xunit;

namespace Proyecto.Tests;

public sealed class BeneficiarioCreateViewTests
{
    [Theory]
    [InlineData("Beneficiario.Dni")]
    [InlineData("Beneficiario.Nombres")]
    [InlineData("Beneficiario.Apellidos")]
    [InlineData("Beneficiario.Direccion")]
    [InlineData("Beneficiario.ComiteId")]
    public void CreateViewKeepsExistingBeneficiaryFieldNames(string fieldName)
    {
        var webRoot = FindWebRoot();
        var viewPath = Path.Combine(
            Path.GetDirectoryName(webRoot)!,
            "Views",
            "Beneficiarios",
            "Create.cshtml");
        var source = File.ReadAllText(viewPath);

        Assert.Contains($"asp-for=\"{fieldName}\"", source, StringComparison.Ordinal);
    }

    private static string FindWebRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "Proyecto", "wwwroot");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new DirectoryNotFoundException("No se encontró Proyecto\\wwwroot para las pruebas de vistas.");
    }
}
