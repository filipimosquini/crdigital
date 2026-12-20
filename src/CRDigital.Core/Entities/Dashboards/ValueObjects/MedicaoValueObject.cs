using System.Text.Json;
using CRDigital.Core.Entities.Dashboards.Service;

namespace CRDigital.Core.Entities.Dashboards.ValueObjects;

public record MedicaoValueObject(long? MedicaoId, int IndicadorId, string Nome, string? Unidade, DateOnly Periodo,
    double? Real, double? Acumulado, string? OverrideValor, string? Origem, double? Meta,
    string? TipoPeriodo, double? LimiteVerde, double? LimiteAmarelo, JsonElement? Payload)
{
    public long? Id => MedicaoId;
    public double? ValorEfetivo => IndicadoresService.Numero(OverrideValor) ?? Real;
    public string? Semaforo => IndicadoresService.Cor(Nome, ValorEfetivo, LimiteVerde, LimiteAmarelo);
    public double? ValorOriginal => IndicadoresService.Numero(Campo("valor_original")) ?? Real;
    public string? Justificativa => Campo("justificativa");

    private string? Campo(string nome)
    {
        return Payload is { ValueKind: JsonValueKind.Object } json && json.TryGetProperty(nome, out var campo)
            ? campo.ToString() : null;
    }
}
