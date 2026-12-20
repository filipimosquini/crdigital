namespace CRDigital.Core.Entities.Compartilhado.ValueObjects;

public record ComentarioValueObject(long Id, string? Autor, string? Texto, DateTime? CriadoEm);
