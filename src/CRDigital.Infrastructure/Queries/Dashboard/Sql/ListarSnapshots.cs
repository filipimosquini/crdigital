namespace CRDigital.Infrastructure;

internal static class ListarSnapshots
{
    internal const string Pagina = """
        from dashboard_snapshot where planta_id = @plantaId
        order by periodo desc, id desc limit @TamanhoPagina offset @Deslocamento
        """;

    internal const string Sql = $"""
        select count(*)::int from dashboard_snapshot where planta_id = @plantaId;
        select id, planta_id PlantaId, periodo, delay, speed_loss SpeedLoss, waste, oee,
            kpi_json ->> 'tendencia' tendencia, recalculado, kpi_json KpiJson
        {Pagina}
        """;
}
