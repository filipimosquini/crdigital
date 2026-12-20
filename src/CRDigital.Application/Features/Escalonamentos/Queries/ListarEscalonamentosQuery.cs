using CRDigital.Application.Common;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Escalonamentos;
using MediatR;

namespace CRDigital.Application.Features.Escalonamentos.Queries;

public record ListarEscalonamentosQuery(PaginacaoValueObject Paginacao) : IRequest<Resultado<ListaValueObject<EscalonamentoAggregate>>>;
