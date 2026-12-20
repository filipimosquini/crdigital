using CRDigital.Application.Common;
using CRDigital.Core.Entities.Dashboards;
using CRDigital.Core.Interfaces;
using MediatR;

namespace CRDigital.Application.Features.Dashboard.Queries;

public class ConsultarDashboardHandler(IConsultas consultas)
    : IRequestHandler<ConsultarDashboardQuery, Resultado<DashboardAggregate>>
{
    public async Task<Resultado<DashboardAggregate>> Handle(ConsultarDashboardQuery request, CancellationToken cancellationToken)
    {
        var dados = await consultas.ConsultarDashboardAsync(request.PlantaId, request.Paginacao, cancellationToken);
        return dados is null
            ? new Resultado<DashboardAggregate>.NaoEncontrado($"Planta {request.PlantaId} não encontrada.")
            : new Resultado<DashboardAggregate>.Sucesso(dados);
    }
}
