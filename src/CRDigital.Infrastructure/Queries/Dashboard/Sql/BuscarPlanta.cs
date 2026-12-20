namespace CRDigital.Infrastructure;

internal static class BuscarPlanta
{
    internal const string Sql = """
        select id, nome, codigo from planta where id = @plantaId
        """;
}
