namespace CRDigital.Core.Entities.Reunioes.ValueObjects;

public record ParticipanteValueObject(int PessoaId, string Nome, string? Email, string? Cargo, bool? Presente, string? Papel);
