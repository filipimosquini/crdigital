namespace CRDigital.Core.Entities.Compartilhado.ValueObjects;

public record ListaValueObject<T>(IReadOnlyList<T> Itens, int Total, int Pagina, int TamanhoPagina);
