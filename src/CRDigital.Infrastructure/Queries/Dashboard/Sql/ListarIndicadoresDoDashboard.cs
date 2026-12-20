namespace CRDigital.Infrastructure;

internal static class ListarIndicadoresDoDashboard
{
    internal const string CamposKpi = """
        v.acumulado, v.override_valor OverrideValor, coalesce(nullif(m.valor, '')::float8, i.meta) meta,
        m.tipo_periodo TipoPeriodo, i.limite_verde LimiteVerde, i.limite_amarelo LimiteAmarelo, v.payload
        """;

    internal const string Sql = $"""
        with pagina as (select * {ListarSnapshots.Pagina}), leituras as (
            select distinct on (periodo, indicador_id) id, periodo, indicador_id, real, origem,
                acumulado, override_valor, payload
            from indicador_valor
            where planta_id = @plantaId and periodo = any(array(select periodo from pagina))
            order by periodo, indicador_id, id desc
        ), metas as (
            select distinct on (periodo, indicador_id) periodo, indicador_id, valor, tipo_periodo
            from meta_indicador
            where planta_id = @plantaId and periodo = any(array(select periodo from pagina))
            order by periodo, indicador_id, id desc
        ), dados as (
            select s.id SnapshotId, i.id IndicadorId, v.id MedicaoId, i.nome, i.unidade, s.periodo,
                case when v.id is not null then v.real else
                    case i.nome when 'Delay' then s.delay when 'Speed Loss' then s.speed_loss
                        when 'Waste' then s.waste when 'OEE' then s.oee end
                end as real,
                case when v.id is null then 'SNAPSHOT' else v.origem end origem, {CamposKpi}
            from pagina s cross join indicador i
            left join leituras v on v.periodo = s.periodo and v.indicador_id = i.id
            left join metas m on m.periodo = s.periodo and m.indicador_id = i.id
            where s.planta_id = @plantaId and i.nome in ('Delay', 'Speed Loss', 'Waste', 'OEE')
        )
        select array_agg(distinct SnapshotId order by SnapshotId) SnapshotIds,
            IndicadorId, MedicaoId, nome, unidade, periodo, real, origem, Acumulado,
            OverrideValor, meta, TipoPeriodo, LimiteVerde, LimiteAmarelo, payload
        from dados
        group by IndicadorId, MedicaoId, nome, unidade, periodo, real, origem, Acumulado,
            OverrideValor, meta, TipoPeriodo, LimiteVerde, LimiteAmarelo, payload
        order by IndicadorId, min(SnapshotId)
        """;
}
