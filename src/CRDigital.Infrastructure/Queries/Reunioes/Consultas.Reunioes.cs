using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Reunioes;
using CRDigital.Core.Entities.Reunioes.DTOs;
using Dapper;

namespace CRDigital.Infrastructure;

public partial class Consultas
{
    public Task<ListaValueObject<ReuniaoListadaAggregate>> ListarReunioesAsync(
        int? plantaId, string? nivel, PaginacaoValueObject paginacao, CancellationToken ct)
    {
        var parametros = new { plantaId, nivel, paginacao.TamanhoPagina, Deslocamento = paginacao.CalcularDeslocamento() };
        return LerPaginaAsync(ListarReunioesComTotais.Sql, parametros, paginacao, LerReunioesAsync, ct);
    }

    private static Task<ReuniaoListadaAggregate[]> LerReunioesAsync(SqlMapper.GridReader conjuntos)
    {
        var itens = conjuntos.Read<ReuniaoDto, PlantaValueObject, TotaisReuniaoDto, ReuniaoListadaAggregate>(
            (r, planta, t) => new ReuniaoListadaAggregate(r.Id, r.PlantaId, planta,
                r.Nivel, DateOnly.FromDateTime(r.DataReuniao), r.DiaSemana, r.Inicio, r.Fim, r.Status,
                r.CampoTimerSegundos, r.ResumoTexto, r.CalculadoAt, t.Participantes, t.Presentes,
                t.Piaps, t.Abertos), splitOn: "id,participantes");
        return Task.FromResult(itens.ToArray());
    }
}
