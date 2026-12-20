using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Application.Common;
using CRDigital.Core.Entities.Reunioes;
using MediatR;

namespace CRDigital.Application.Features.Reunioes.Queries.ResumirReuniao;

public record ResumirReuniaoQuery(long Id, PaginacaoValueObject Paginacao) : IRequest<Resultado<ResumoAggregate>>;
