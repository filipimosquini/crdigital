using CRDigital.Core.Entities.Escalonamentos.ValueObjects;
using CRDigital.Core.Entities.Piaps.ValueObjects;

namespace CRDigital.Core.Entities.Escalonamentos;

public record EscalonamentoAggregate(long Id, long PiapId, string NivelOrigem, string NivelDestino,
    long? CampoEscalonadoId, string? Motivo, DateTime? CriadoEm, EventoValueObject? EscalonamentoAnterior,
    PiapResumoValueObject PiapResumo)
    : EventoValueObject(Id, PiapId, NivelOrigem, NivelDestino, CampoEscalonadoId, Motivo, CriadoEm);
