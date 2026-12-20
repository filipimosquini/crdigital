namespace CRDigital.Core.Entities.Escalonamentos.ValueObjects;

public record EventoValueObject(long Id, long PiapId, string NivelOrigem, string NivelDestino,
    long? CampoEscalonadoId, string? Motivo, DateTime? CriadoEm);
