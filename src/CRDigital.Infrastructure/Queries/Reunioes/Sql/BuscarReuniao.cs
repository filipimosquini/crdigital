namespace CRDigital.Infrastructure;

internal static class BuscarReuniao
{
    internal const string Sql = $"""
        select {ListarReunioesComTotais.CamposReuniao}
        from reuniao r join planta p on p.id = r.planta_id where r.id = @id
        """;
}
