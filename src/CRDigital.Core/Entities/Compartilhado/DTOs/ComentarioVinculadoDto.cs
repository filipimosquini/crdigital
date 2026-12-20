using CRDigital.Core.Entities.Compartilhado.ValueObjects;

namespace CRDigital.Core.Entities.Compartilhado.DTOs;

public record ComentarioVinculadoDto(long EntidadeId, long Id, string? Autor, string? Texto, DateTime? CriadoEm)
{
    public ComentarioValueObject Comentario => new(Id, Autor, Texto, CriadoEm);
}
