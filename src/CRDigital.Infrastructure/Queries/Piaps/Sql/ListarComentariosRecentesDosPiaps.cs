namespace CRDigital.Infrastructure;

internal static class ListarComentariosRecentesDosPiaps
{
    internal const string CamposComentario = """
        c.id, p.nome autor, c.texto, c.criado_em CriadoEm
        """;

    internal const string Sql = $"""
        select c.entidade_id EntidadeId, {CamposComentario}
        from ({ListarPiapsComAutor.Pagina}) i
        cross join lateral (
            select id, entidade_id, pessoa_id, texto, criado_em from comentario
            where entidade_tipo = 'PIAP' and entidade_id = i.id
            order by criado_em desc, id desc limit 5
        ) c
        left join pessoa p on p.id = c.pessoa_id
        order by c.entidade_id, c.criado_em desc, c.id desc
        """;
}
