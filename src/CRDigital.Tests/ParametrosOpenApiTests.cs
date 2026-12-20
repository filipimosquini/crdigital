using CRDigital.Api.Infrastructure;
using Microsoft.OpenApi;
using Xunit;

namespace CRDigital.Tests;

public class ParametrosOpenApiTests
{
    [Theory]
    [InlineData(ParameterLocation.Path, "plantaId", "int32")]
    [InlineData(ParameterLocation.Query, "TamanhoPagina", "int32")]
    [InlineData(ParameterLocation.Path, "id", "int64")]
    public async Task SwaggerRecebeTipoInteiroSemAlternativaTextual(ParameterLocation local, string nome, string formato)
    {
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Integer | JsonSchemaType.String,
            Format = formato,
            Pattern = "^[0-9]+$",
            Minimum = "1"
        };
        var operation = new OpenApiOperation
        {
            Parameters = [new OpenApiParameter { In = local, Name = nome, Schema = schema }]
        };

        await ParametrosOpenApi.AjustarInteiros(operation, null!, default);

        Assert.Equal(JsonSchemaType.Integer, schema.Type);
        Assert.Equal(formato, schema.Format);
        Assert.Equal("1", schema.Minimum);
        Assert.Null(schema.Pattern);
    }
}
