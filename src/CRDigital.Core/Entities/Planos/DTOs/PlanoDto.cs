namespace CRDigital.Core.Entities.Planos.DTOs;

public record PlanoDto(long Id, string? Descricao, DateTime? Prazo, string? Status, string? Semaforo, bool? Concluido);
