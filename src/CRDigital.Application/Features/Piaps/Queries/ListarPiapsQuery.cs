using CRDigital.Application.Common;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Piaps;
using MediatR;

namespace CRDigital.Application.Features.Piaps.Queries;

public record ListarPiapsQuery(PaginacaoValueObject Paginacao) : IRequest<Resultado<ListaValueObject<PiapAggregate>>>;
