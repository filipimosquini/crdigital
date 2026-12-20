using CRDigital.Core.Entities.Compartilhado.ValueObjects;

namespace CRDigital.Core.Entities.Reunioes;

public record ReuniaoAggregate(long Id, int PlantaId, PlantaValueObject Planta, string Nivel, DateOnly DataReuniao,
    string? DiaSemana, DateTime? Inicio, DateTime? Fim, string? Status, int CampoTimerSegundos,
    string? ResumoTexto, DateTime? CalculadoAt)
{
    public string PlantaNome => Planta.Nome;
}
