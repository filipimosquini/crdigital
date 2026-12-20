namespace CRDigital.Application.Common;

public abstract record Resultado<T>
{
    private Resultado()
    {
    }

    public sealed record Sucesso(T Dados) : Resultado<T>;
    public sealed record NaoEncontrado(string Mensagem) : Resultado<T>;
    public sealed record Invalido(string[] Mensagens) : Resultado<T>;
}
