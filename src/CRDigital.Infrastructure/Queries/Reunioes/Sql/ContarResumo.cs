namespace CRDigital.Infrastructure;

internal static class ContarResumo
{
    internal const string Sql = """
        select
            (select count(*)::int from reuniao_usuario where reuniao_id = @id) Participantes,
            count(*)::int Pilares,
            (select count(*)::int from indicador_valor where reuniao_id = @id and indicador_id is not null) Indicadores,
            (select count(*)::int from plano_acao where reuniao_id = @id) PlanosAcao,
            (select count(*)::int from piap where reuniao_id = @id) Piaps,
            (select count(*)::int from comentario where entidade_tipo = 'REUNIAO' and entidade_id = @id) Comentarios,
            coalesce(sum(timer_segundos), 0) TempoTotalPilaresSegundos
        from reuniao_pilar where reuniao_id = @id
        """;
}
