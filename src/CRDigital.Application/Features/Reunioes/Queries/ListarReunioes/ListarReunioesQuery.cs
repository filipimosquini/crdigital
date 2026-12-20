using CRDigital.Application.Common;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Reunioes;
using MediatR;

namespace CRDigital.Application.Features.Reunioes.Queries.ListarReunioes;

public record ListarReunioesQuery(int? PlantaId, string? Nivel, PaginacaoValueObject Paginacao) : IRequest<Resultado<ListaValueObject<ReuniaoListadaAggregate>>>;
