using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Escalonamentos;
using CRDigital.Core.Entities.Escalonamentos.ValueObjects;
using CRDigital.Core.Entities.Piaps.ValueObjects;
using Dapper;

namespace CRDigital.Infrastructure;

public partial class Consultas
{
    public Task<ListaValueObject<EscalonamentoAggregate>> ListarEscalonamentosAsync(PaginacaoValueObject paginacao, CancellationToken ct)
    {
        var parametros = new { paginacao.TamanhoPagina, Deslocamento = paginacao.CalcularDeslocamento() };
        return LerPaginaAsync(ListarEscalonamentosComOrigem.Sql, parametros, paginacao, LerEscalonamentosAsync, ct);
    }

    private static Task<EscalonamentoAggregate[]> LerEscalonamentosAsync(SqlMapper.GridReader conjuntos)
    {
        var itens = conjuntos.Read<EventoValueObject, EventoValueObject, PiapResumoValueObject, EscalonamentoAggregate>(
            (e, anterior, piap) => new EscalonamentoAggregate(e.Id, e.PiapId, e.NivelOrigem,
                e.NivelDestino, e.CampoEscalonadoId, e.Motivo, e.CriadoEm, anterior, piap),
            splitOn: "id,problema");
        return Task.FromResult(itens.ToArray());
    }
}
