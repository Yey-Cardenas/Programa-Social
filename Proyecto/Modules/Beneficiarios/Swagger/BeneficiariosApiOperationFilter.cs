using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Proyecto.Modules.Beneficiarios.Swagger;

public sealed class BeneficiariosApiOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var path = context.ApiDescription.RelativePath ?? string.Empty;
        if (context.ApiDescription.HttpMethod != "GET"
            || !path.StartsWith("api/beneficiarios", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (string.Equals(path, "api/beneficiarios", StringComparison.OrdinalIgnoreCase))
        {
            operation.Summary = "Lista beneficiarios de forma paginada";
            operation.Description =
                "Devuelve un arreglo JSON ordenado por Id. X-Total-Count contiene el total visible para el usuario.";
            if (operation.Responses is { } responses
                && responses.TryGetValue("200", out var response)
                && response is OpenApiResponse openApiResponse
                && openApiResponse.Headers is { } headers)
            {
                headers.Add("X-Total-Count", new OpenApiHeader
                {
                    Description = "Cantidad total de beneficiarios visibles para el usuario.",
                    Schema = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Integer,
                        Format = "int32"
                    }
                });
            }
        }
        else if (path.Contains("/dni/", StringComparison.OrdinalIgnoreCase))
        {
            operation.Summary = "Obtiene un beneficiario por DNI";
        }
        else
        {
            operation.Summary = "Obtiene un beneficiario por Id";
        }
    }
}
