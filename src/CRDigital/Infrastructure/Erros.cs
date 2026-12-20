using System.Data.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace CRDigital.Api.Infrastructure;

public class Erros : IExceptionHandler
{
    public static object Validacao(IEnumerable<string> mensagens) => new { erros = mensagens };

    public static object NaoEncontrado(string mensagem) => new { erro = mensagem };

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is ValidationException validation)
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(Validacao(validation.Errors.Select(e => e.ErrorMessage)), ct);
            return true;
        }

        if (exception is DbException or TimeoutException)
        {
            context.Response.StatusCode = 503;
            await context.Response.WriteAsJsonAsync(new { status = "erro", servico = "cr-digital", banco = "indisponível" }, ct);
            return true;
        }

        return false;
    }
}
