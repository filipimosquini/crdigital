namespace CRDigital.Infrastructure;

internal static class ListarMedicoesDaReuniao
{
    internal const string Sql = $"""
        select i.id IndicadorId, v.id MedicaoId, i.nome, i.unidade, v.periodo, v.real, v.origem, {ListarIndicadoresDoDashboard.CamposKpi}
        from indicador_valor v join indicador i on i.id = v.indicador_id
        left join lateral (
            select valor, tipo_periodo from meta_indicador
            where planta_id = v.planta_id and periodo = v.periodo and indicador_id = v.indicador_id
              and planta_id = (select planta_id from reuniao where id = @id)
            order by id desc limit 1
        ) m on true
        where v.reuniao_id = @id order by v.id
        limit @TamanhoPagina offset @Deslocamento
        """;
}
