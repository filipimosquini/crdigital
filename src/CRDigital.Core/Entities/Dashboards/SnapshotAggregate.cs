using System.Text.Json;
namespace CRDigital.Core.Entities.Dashboards;

public record SnapshotAggregate(long Id, int PlantaId, DateOnly Periodo, double? Delay, double? SpeedLoss,
    double? Waste, double? Oee, string? Tendencia, bool Recalculado, JsonElement? KpiJson, int[] IndicesKpis);
