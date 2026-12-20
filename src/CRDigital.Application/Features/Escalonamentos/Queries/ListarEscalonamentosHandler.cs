using CRDigital.Application.Common;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Escalonamentos;
using CRDigital.Core.Interfaces;
using MediatR;

namespace CRDigital.Application.Features.Escalonamentos.Queries;

public class ListarEscalonamentosHandler(IConsultas consultas)
    : IRequestHandler<ListarEscalonamentosQuery, Resultado<ListaValueObject<EscalonamentoAggregate>>>
{
    public async Task<Resultado<ListaValueObject<EscalonamentoAggregate>>> Handle(ListarEscalonamentosQuery request, CancellationToken cancellationToken)
    {
        var dados = await consultas.ListarEscalonamentosAsync(request.Paginacao, cancellationToken);
        return new Resultado<ListaValueObject<EscalonamentoAggregate>>.Sucesso(dados);
    }
}
