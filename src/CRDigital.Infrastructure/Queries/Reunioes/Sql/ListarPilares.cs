namespace CRDigital.Infrastructure;

internal static class ListarPilares
{
    internal const string Sql = """
        select r.pilar_id PilarId, p.descricao, p.ordem::int ordem, r.timer_segundos TimerSegundos, r.observacao
        from reuniao_pilar r join pilar p on p.id = r.pilar_id
        where r.reuniao_id = @id order by p.ordem, r.pilar_id
        limit @TamanhoPagina offset @Deslocamento
        """;
}
