using CRDigital.Application.Common;
using CRDigital.Core.Entities.Saude.ValueObjects;
using CRDigital.Core.Interfaces;
using MediatR;

namespace CRDigital.Application.Features.Saude.Queries;

public class VerificarSaudeHandler(IConsultas consultas)
    : IRequestHandler<VerificarSaudeQuery, Resultado<SaudeValueObject>>
{
    public async Task<Resultado<SaudeValueObject>> Handle(VerificarSaudeQuery request, CancellationToken cancellationToken)
    {
        var dados = await consultas.VerificarSaudeAsync(cancellationToken);
        return new Resultado<SaudeValueObject>.Sucesso(dados);
    }
}
