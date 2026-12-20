using CRDigital.Application.Common;
using CRDigital.Core.Entities.Reunioes;
using CRDigital.Core.Interfaces;
using MediatR;

namespace CRDigital.Application.Features.Reunioes.Queries.ResumirReuniao;

public class ResumirReuniaoHandler(IConsultas consultas)
    : IRequestHandler<ResumirReuniaoQuery, Resultado<ResumoAggregate>>
{
    public async Task<Resultado<ResumoAggregate>> Handle(ResumirReuniaoQuery request, CancellationToken cancellationToken)
    {
        var dados = await consultas.ResumirReuniaoAsync(request.Id, request.Paginacao, cancellationToken);
        return dados is null
            ? new Resultado<ResumoAggregate>.NaoEncontrado($"Reunião {request.Id} não encontrada.")
            : new Resultado<ResumoAggregate>.Sucesso(dados);
    }
}
