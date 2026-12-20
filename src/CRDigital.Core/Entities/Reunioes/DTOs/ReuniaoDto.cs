using CRDigital.Core.Entities.Compartilhado.ValueObjects;

namespace CRDigital.Core.Entities.Reunioes.DTOs;

public record ReuniaoDto(long Id, int PlantaId, string Nivel, DateTime DataReuniao,
    string? DiaSemana, DateTime? Inicio, DateTime? Fim, string? Status, int CampoTimerSegundos,
    string? ResumoTexto, DateTime? CalculadoAt)
{
    public ReuniaoAggregate ComPlanta(PlantaValueObject planta) =>
        new(Id, PlantaId, planta, Nivel, DateOnly.FromDateTime(DataReuniao), DiaSemana,
            Inicio, Fim, Status, CampoTimerSegundos, ResumoTexto, CalculadoAt);
}
