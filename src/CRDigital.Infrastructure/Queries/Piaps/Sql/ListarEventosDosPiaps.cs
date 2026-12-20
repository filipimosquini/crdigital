namespace CRDigital.Infrastructure;

internal static class ListarEventosDosPiaps
{
    internal const string Sql = $"""
        select {ListarEscalonamentosComOrigem.CamposEvento} from escalonamento e
        where e.piap_id in ({ListarPiapsComAutor.Pagina})
        order by e.id
        """;
}
