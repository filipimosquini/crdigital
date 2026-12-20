namespace CRDigital.Infrastructure;

internal static class ListarEscalonamentosComOrigem
{
    internal const string CamposEvento = """
        e.id, e.piap_id PiapId, e.nivel_origem NivelOrigem, e.nivel_destino NivelDestino,
        e.campo_escalonado_id CampoEscalonadoId, e.motivo, e.criado_em CriadoEm
        """;

    internal const string Sql = $"""
        select count(*)::int from escalonamento where piap_id is not null;
        with pagina as (
            select * from escalonamento where piap_id is not null
            order by id limit @TamanhoPagina offset @Deslocamento
        )
        select {CamposEvento},
            a.id, a.piap_id PiapId, a.nivel_origem NivelOrigem, a.nivel_destino NivelDestino,
            a.campo_escalonado_id CampoEscalonadoId, a.motivo, a.criado_em CriadoEm,
            p.problema, p.status, p.planta_id PlantaId
        from pagina e
        join piap p on p.id = e.piap_id
        left join escalonamento a on a.id = e.campo_escalonado_id
        order by e.id
        """;
}
