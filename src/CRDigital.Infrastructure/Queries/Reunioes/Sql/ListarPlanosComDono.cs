namespace CRDigital.Infrastructure;

internal static class ListarPlanosComDono
{
    internal const string Pagina = """
        select id from plano_acao where reuniao_id = @id
        order by id limit @TamanhoPagina offset @Deslocamento
        """;

    internal const string Sql = $"""
        select a.id, a.descricao, a.prazo, a.status, a.semaforo, a.concluido, p.id, p.nome, p.cargo
        from plano_acao a left join pessoa p on p.id = a.dono_id
        where a.id in ({Pagina}) order by a.id
        """;
}
