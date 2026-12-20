namespace CRDigital.Infrastructure;

internal static class ListarComentariosDosPlanos
{
    internal const string Sql = $"""
        select c.entidade_id EntidadeId, {ListarComentariosRecentesDosPiaps.CamposComentario}
        from comentario c
        left join pessoa p on p.id = c.pessoa_id
        where c.entidade_tipo = 'PLANO' and c.entidade_id in ({ListarPlanosComDono.Pagina})
        order by c.criado_em desc, c.id desc
        """;
}
