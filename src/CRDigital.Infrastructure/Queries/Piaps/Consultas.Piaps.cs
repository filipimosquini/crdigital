using CRDigital.Core.Entities.Compartilhado.DTOs;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Escalonamentos.ValueObjects;
using CRDigital.Core.Entities.Piaps;
using CRDigital.Core.Entities.Piaps.DTOs;
using Dapper;

namespace CRDigital.Infrastructure;

public partial class Consultas
{
    private const string LotePiaps = $"""
        {ListarEventosDosPiaps.Sql};
        {ListarComentariosRecentesDosPiaps.Sql};
        {ListarPiapsComAutor.Sql}
        """;

    public Task<ListaValueObject<PiapAggregate>> ListarPiapsAsync(PaginacaoValueObject paginacao, CancellationToken ct)
    {
        var parametros = new { id = (long?)null, paginacao.TamanhoPagina, Deslocamento = paginacao.CalcularDeslocamento() };
        return LerPaginaAsync("select count(*)::int from piap;" + LotePiaps, parametros, paginacao, LerPiapsAsync, ct);
    }

    private static async Task<PiapAggregate[]> LerPiapsAsync(SqlMapper.GridReader conjuntos)
    {
        var eventos = (await conjuntos.ReadAsync<EventoValueObject>()).ToLookup(e => e.PiapId);
        var comentarios = (await conjuntos.ReadAsync<ComentarioVinculadoDto>())
            .ToLookup(c => c.EntidadeId, c => c.Comentario);
        return conjuntos.Read<PiapDto, PessoaValueObject, PiapAggregate>((i, autor) =>
            new PiapAggregate(i.Id, i.PlantaId, i.ReuniaoId, autor, i.Problema, i.Impacto, i.AcaoImediata,
                i.Top3, i.GoAndSee, i.SuporteSolicitado, i.Status, i.CriadoEm,
                eventos[i.Id].ToArray(), comentarios[i.Id].ToArray()), splitOn: "id").ToArray();
    }
}
