using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CRDigital.Api.Infrastructure;

public static class ParametrosOpenApi
{
    public static Task AjustarInteiros(OpenApiOperation operation, OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        // O Swagger UI valida parâmetros inteiros pelo tipo único, sem a alternativa textual do JSON.
        foreach (var parametro in operation.Parameters ?? [])
        {
            if (parametro.In is ParameterLocation.Path or ParameterLocation.Query &&
                parametro.Schema is OpenApiSchema schema &&
                schema.Type == (JsonSchemaType.Integer | JsonSchemaType.String))
            {
                schema.Type = JsonSchemaType.Integer;
                schema.Pattern = null;
            }
        }

        return Task.CompletedTask;
    }
}
