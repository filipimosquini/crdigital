using CRDigital.Core.Entities.Compartilhado.DTOs;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Dashboards.DTOs;
using CRDigital.Core.Entities.Planos;
using CRDigital.Core.Entities.Planos.DTOs;
using CRDigital.Core.Entities.Reunioes;
using CRDigital.Core.Entities.Reunioes.DTOs;
using CRDigital.Core.Entities.Reunioes.ValueObjects;
using Dapper;

namespace CRDigital.Infrastructure;

public partial class Consultas
{
    private const string LoteResumo = $"""
        {BuscarReuniao.Sql};
        {ContarResumo.Sql};
        {ListarParticipantes.Sql};
        {ListarPilares.Sql};
        {ListarMedicoesDaReuniao.Sql};
        {ListarComentariosDaReuniao.Sql};
        {ListarComentariosDosPlanos.Sql};
        {ListarPlanosComDono.Sql};
        {LotePiaps}
        """;

    public Task<ResumoAggregate?> ResumirReuniaoAsync(long id, PaginacaoValueObject paginacao, CancellationToken ct)
    {
        var parametros = new { id, paginacao.TamanhoPagina, Deslocamento = paginacao.CalcularDeslocamento() };
        return LerConjuntosAsync(LoteResumo, parametros,
            conjuntos => LerResumoAsync(conjuntos, paginacao), ct);
    }

    private static async Task<ResumoAggregate?> LerResumoAsync(SqlMapper.GridReader conjuntos, PaginacaoValueObject paginacao)
    {
        var reuniao = conjuntos.Read<ReuniaoDto, PlantaValueObject, ReuniaoAggregate>(
            (r, planta) => r.ComPlanta(planta), splitOn: "id").SingleOrDefault();
        if (reuniao is null)
        {
            return null;
        }

        var totais = await conjuntos.ReadSingleAsync<TotaisResumoDto>();
        var participantes = await conjuntos.ReadAsync<ParticipanteValueObject>();
        var pilares = await conjuntos.ReadAsync<PilarValueObject>();
        var medicoes = await conjuntos.ReadAsync<MedicaoDto>();
        var comentarios = await conjuntos.ReadAsync<ComentarioValueObject>();
        var porPlano = (await conjuntos.ReadAsync<ComentarioVinculadoDto>())
            .ToLookup(c => c.EntidadeId, c => c.Comentario);
        var planos = conjuntos.Read<PlanoDto, PessoaValueObject, PlanoAggregate>((a, dono) =>
            new PlanoAggregate(a.Id, dono, a.Descricao, a.Prazo is DateTime prazo ? DateOnly.FromDateTime(prazo) : null,
                a.Status, a.Semaforo, a.Concluido, porPlano[a.Id].ToArray()), splitOn: "id");
        var piaps = await LerPiapsAsync(conjuntos);
        return new ResumoAggregate(reuniao, participantes.ToArray(), pilares.ToArray(),
            medicoes.Select(MapearMedicao).ToArray(), planos.ToArray(), piaps, comentarios.ToArray(),
            totais, paginacao.Pagina, paginacao.TamanhoPagina);
    }
}
