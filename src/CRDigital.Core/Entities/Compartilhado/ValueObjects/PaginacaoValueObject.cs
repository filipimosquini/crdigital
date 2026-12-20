using System.ComponentModel.DataAnnotations;

namespace CRDigital.Core.Entities.Compartilhado.ValueObjects;

public record PaginacaoValueObject
{
    [Range(1, int.MaxValue)]
    public int Pagina { get; init; } = 1;

    [Range(1, 100)]
    public int TamanhoPagina { get; init; } = 50;

    public PaginacaoValueObject() { }

    public PaginacaoValueObject(int pagina, int tamanhoPagina = 50)
    {
        Pagina = pagina;
        TamanhoPagina = tamanhoPagina;
    }

    public long CalcularDeslocamento() => ((long)Pagina - 1) * TamanhoPagina;
}
