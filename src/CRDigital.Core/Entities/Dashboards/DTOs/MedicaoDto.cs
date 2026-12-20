namespace CRDigital.Core.Entities.Dashboards.DTOs;

public record MedicaoDto(int IndicadorId, long? MedicaoId, string Nome, string? Unidade, DateTime Periodo,
    double? Real, string? Origem, double? Acumulado, string? OverrideValor, double? Meta,
    string? TipoPeriodo, double? LimiteVerde, double? LimiteAmarelo, string? Payload);
