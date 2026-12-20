using CRDigital.Api.Infrastructure;
using CRDigital.Application.Common;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CRDigital.Controllers;

[ApiController]
public abstract class MainController(ISender sender) : ControllerBase
{
    protected async Task<ActionResult<T>> Executar<T>(IRequest<Resultado<T>> consulta, CancellationToken ct)
    {
        var resultado = await sender.Send(consulta, ct);
        return resultado switch
        {
            Resultado<T>.Sucesso sucesso => Ok(sucesso.Dados),
            Resultado<T>.Invalido invalido => BadRequest(Erros.Validacao(invalido.Mensagens)),
            Resultado<T>.NaoEncontrado ausente => NotFound(Erros.NaoEncontrado(ausente.Mensagem)),
            _ => throw new InvalidOperationException()
        };
    }
}
