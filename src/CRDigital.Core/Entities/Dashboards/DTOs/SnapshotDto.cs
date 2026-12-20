namespace CRDigital.Core.Entities.Dashboards.DTOs;

public record SnapshotDto(long Id, int PlantaId, DateTime Periodo, double? Delay, double? SpeedLoss,
    double? Waste, double? Oee, string? Tendencia, bool Recalculado, string? KpiJson);
