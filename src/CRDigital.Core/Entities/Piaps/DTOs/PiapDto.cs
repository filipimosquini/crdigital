namespace CRDigital.Core.Entities.Piaps.DTOs;

public record PiapDto(long Id, int PlantaId, long ReuniaoId, string Problema, string? Impacto,
    string? AcaoImediata, bool Top3, bool GoAndSee, bool SuporteSolicitado, string? Status, DateTime? CriadoEm);
