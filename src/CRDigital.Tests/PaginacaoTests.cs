using System.ComponentModel.DataAnnotations;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using Xunit;

namespace CRDigital.Tests;

public class PaginacaoTests
{
    [Theory]
    [InlineData(0, 50, false)]
    [InlineData(-1, 10, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    [InlineData(1, 1, true)]
    [InlineData(2, 100, true)]
    public void ValidaLimites(int pagina, int tamanho, bool valido)
    {
        var pedido = new PaginacaoValueObject(pagina, tamanho);
        Assert.Equal(valido, Validator.TryValidateObject(pedido, new ValidationContext(pedido), null, true));
    }

    [Fact]
    public void CalculaDeslocamentoSemEstouro()
    {
        Assert.Equal(0L, new PaginacaoValueObject().CalcularDeslocamento());
        Assert.Equal(50L, new PaginacaoValueObject(2).CalcularDeslocamento());
        Assert.Equal(214748364600L, new PaginacaoValueObject(int.MaxValue, 100).CalcularDeslocamento());
    }
}
