using CRDigital.Core.Entities.Compartilhado.ValueObjects;

namespace CRDigital.Core.Entities.Reunioes;

public record ReuniaoListadaAggregate(long Id, int PlantaId, PlantaValueObject Planta, string Nivel, DateOnly DataReuniao,
    string? DiaSemana, DateTime? Inicio, DateTime? Fim, string? Status, int CampoTimerSegundos,
    string? ResumoTexto, DateTime? CalculadoAt, int TotalParticipantes, int TotalPresentes,
    int TotalPiaps, int TotalPlanosAbertos)
    : ReuniaoAggregate(Id, PlantaId, Planta, Nivel, DataReuniao, DiaSemana, Inicio, Fim, Status,
        CampoTimerSegundos, ResumoTexto, CalculadoAt);
