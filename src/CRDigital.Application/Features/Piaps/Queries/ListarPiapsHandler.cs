using CRDigital.Application.Common;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Piaps;
using CRDigital.Core.Interfaces;
using MediatR;

namespace CRDigital.Application.Features.Piaps.Queries;

public class ListarPiapsHandler(IConsultas consultas)
    : IRequestHandler<ListarPiapsQuery, Resultado<ListaValueObject<PiapAggregate>>>
{
    public async Task<Resultado<ListaValueObject<PiapAggregate>>> Handle(ListarPiapsQuery request, CancellationToken cancellationToken)
    {
        var dados = await consultas.ListarPiapsAsync(request.Paginacao, cancellationToken);
        return new Resultado<ListaValueObject<PiapAggregate>>.Sucesso(dados);
    }
}
