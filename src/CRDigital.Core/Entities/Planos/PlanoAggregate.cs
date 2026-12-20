using CRDigital.Core.Entities.Compartilhado.ValueObjects;

namespace CRDigital.Core.Entities.Planos;

public record PlanoAggregate(long Id, PessoaValueObject? Dono, string? Descricao, DateOnly? Prazo, string? Status,
    string? Semaforo, bool? Concluido, ComentarioValueObject[] Comentarios);
