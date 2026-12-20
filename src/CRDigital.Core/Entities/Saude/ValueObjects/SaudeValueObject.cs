namespace CRDigital.Core.Entities.Saude.ValueObjects;

public record SaudeValueObject(string Status, string Servico = "cr-digital", string Banco = "postgres");
