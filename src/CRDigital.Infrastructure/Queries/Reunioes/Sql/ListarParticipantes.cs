namespace CRDigital.Infrastructure;

internal static class ListarParticipantes
{
    internal const string Sql = """
        select u.pessoa_id PessoaId, p.nome, p.email, p.cargo, u.presente, u.papel
        from reuniao_usuario u join pessoa p on p.id = u.pessoa_id
        where u.reuniao_id = @id order by u.pessoa_id
        limit @TamanhoPagina offset @Deslocamento
        """;
}
