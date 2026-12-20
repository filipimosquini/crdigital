namespace CRDigital.Infrastructure;

internal static class ListarPiapsComAutor
{
    internal const string Pagina = """
        select id from piap where (@id::bigint is null or reuniao_id = @id)
        order by id limit @TamanhoPagina offset @Deslocamento
        """;

    internal const string Sql = $"""
        select i.id, i.planta_id PlantaId, i.reuniao_id ReuniaoId, i.problema, i.impacto,
            i.acao_imediata AcaoImediata, i.top3, i.go_and_see GoAndSee,
            i.suporte_solicitado SuporteSolicitado, i.status, i.criado_em CriadoEm,
            p.id, p.nome, p.cargo
        from piap i left join pessoa p on p.id = i.criado_por
        where i.id in ({Pagina})
        order by i.id
        """;
}
