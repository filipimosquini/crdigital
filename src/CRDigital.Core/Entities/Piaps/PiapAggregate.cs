using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Escalonamentos.ValueObjects;

namespace CRDigital.Core.Entities.Piaps;

public record PiapAggregate(long Id, int PlantaId, long ReuniaoId, PessoaValueObject? CriadoPor, string Problema,
    string? Impacto, string? AcaoImediata, bool Top3, bool GoAndSee, bool SuporteSolicitado,
    string? Status, DateTime? CriadoEm, EventoValueObject[] Escalonamentos, ComentarioValueObject[] Comentarios)
{
    public int? CriadoPorId => CriadoPor?.Id;
}
