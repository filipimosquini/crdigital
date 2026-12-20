using System.Text.Json;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Dashboards;
using CRDigital.Core.Entities.Dashboards.DTOs;
using CRDigital.Core.Entities.Dashboards.ValueObjects;
using Dapper;

namespace CRDigital.Infrastructure;

public partial class Consultas
{
    private const string LoteDashboard = $"""
        {BuscarPlanta.Sql};
        {ListarSnapshots.Sql};
        {ListarIndicadoresDoDashboard.Sql}
        """;

    private static MedicaoValueObject MapearMedicao(MedicaoDto m) =>
        new(m.MedicaoId, m.IndicadorId, m.Nome, m.Unidade, DateOnly.FromDateTime(m.Periodo),
            m.Real, m.Acumulado, m.OverrideValor, m.Origem, m.Meta, m.TipoPeriodo,
            m.LimiteVerde, m.LimiteAmarelo, LerJson(m.Payload));

    private static JsonElement? LerJson(string? valor) =>
        valor is null ? null : JsonSerializer.Deserialize<JsonElement?>(valor);

    public Task<DashboardAggregate?> ConsultarDashboardAsync(int plantaId, PaginacaoValueObject paginacao, CancellationToken ct)
    {
        var parametros = new { plantaId, paginacao.TamanhoPagina, Deslocamento = paginacao.CalcularDeslocamento() };
        return LerConjuntosAsync(LoteDashboard, parametros,
            conjuntos => LerDashboardAsync(conjuntos, paginacao), ct);
    }

    private static async Task<DashboardAggregate?> LerDashboardAsync(SqlMapper.GridReader conjuntos, PaginacaoValueObject paginacao)
    {
        var planta = await conjuntos.ReadSingleOrDefaultAsync<PlantaValueObject>();
        if (planta is null)
        {
            return null;
        }

        var total = await conjuntos.ReadSingleAsync<int>();
        var historico = await conjuntos.ReadAsync<SnapshotDto>();
        var grupos = conjuntos.Read<VinculosKpi, MedicaoDto, (long[] Ids, MedicaoValueObject Kpi)>(
            (vinculos, dados) => (vinculos.SnapshotIds, MapearMedicao(dados)), splitOn: "IndicadorId").AsList();
        var indices = grupos.SelectMany((grupo, indice) =>
            grupo.Ids.Select(id => (SnapshotId: id, Indice: indice)))
            .ToLookup(item => item.SnapshotId, item => item.Indice);
        var snapshots = historico.Select(s => new SnapshotAggregate(s.Id, s.PlantaId,
            DateOnly.FromDateTime(s.Periodo), s.Delay, s.SpeedLoss, s.Waste, s.Oee, s.Tendencia,
            s.Recalculado, LerJson(s.KpiJson), indices[s.Id].ToArray()));
        return new DashboardAggregate(planta, snapshots.ToArray(), grupos.Select(g => g.Kpi).ToArray(),
            total, paginacao.Pagina, paginacao.TamanhoPagina);
    }

    private sealed class VinculosKpi
    {
        public long[] SnapshotIds { get; init; } = [];
    }
}
