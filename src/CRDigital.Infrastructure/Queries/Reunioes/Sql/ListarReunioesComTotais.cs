namespace CRDigital.Infrastructure;

internal static class ListarReunioesComTotais
{
    internal const string CamposReuniao = """
        r.id, r.planta_id PlantaId, r.nivel, r.data_reuniao DataReuniao, r.dia_semana DiaSemana,
        r.inicio, r.fim, r.status, r.campo_timer_segundos CampoTimerSegundos,
        r.resumo_texto ResumoTexto, r.calculado_at CalculadoAt, p.id, p.nome, p.codigo
        """;

    private const string Filtro = """
        from reuniao r
        where r.planta_id is not null
          and (@plantaId::int is null or r.planta_id = @plantaId)
          and (@nivel::text is null or r.nivel = @nivel)
        """;

    internal const string Sql = $"""
        select count(*)::int {Filtro};
        with pagina as (
            select r.* {Filtro}
            order by r.id limit @TamanhoPagina offset @Deslocamento
        )
        select {CamposReuniao}, u.participantes, u.presentes,
            (select count(*)::int from piap where reuniao_id = r.id) piaps,
            (select count(*)::int from plano_acao where reuniao_id = r.id
                and not concluido and status not in ('CANCELADO', 'CONCLUIDO')) abertos
        from pagina r
        join planta p on p.id = r.planta_id
        cross join lateral (
            select count(*)::int participantes, count(*) filter (where presente)::int presentes
            from reuniao_usuario where reuniao_id = r.id
        ) u
        order by r.id
        """;
}
