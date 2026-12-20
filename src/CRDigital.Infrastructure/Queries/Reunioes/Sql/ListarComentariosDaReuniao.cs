namespace CRDigital.Infrastructure;

internal static class ListarComentariosDaReuniao
{
    internal const string Sql = $"""
        select {ListarComentariosRecentesDosPiaps.CamposComentario}
        from comentario c left join pessoa p on p.id = c.pessoa_id
        where c.entidade_tipo = 'REUNIAO' and c.entidade_id = @id
        order by c.criado_em desc, c.id desc
        limit @TamanhoPagina offset @Deslocamento
        """;
}
