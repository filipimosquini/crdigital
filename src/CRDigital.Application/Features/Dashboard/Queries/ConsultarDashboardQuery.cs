using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Application.Common;
using CRDigital.Core.Entities.Dashboards;
using MediatR;

namespace CRDigital.Application.Features.Dashboard.Queries;

public record ConsultarDashboardQuery(int PlantaId, PaginacaoValueObject Paginacao) : IRequest<Resultado<DashboardAggregate>>;
