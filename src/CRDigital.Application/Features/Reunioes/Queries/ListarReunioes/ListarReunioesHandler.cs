using CRDigital.Application.Common;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Reunioes;
using CRDigital.Core.Interfaces;
using FluentValidation;
using MediatR;

namespace CRDigital.Application.Features.Reunioes.Queries.ListarReunioes;

public class ListarReunioesHandler(IConsultas consultas, IValidator<ListarReunioesQuery> validator)
    : IRequestHandler<ListarReunioesQuery, Resultado<ListaValueObject<ReuniaoListadaAggregate>>>
{
    public async Task<Resultado<ListaValueObject<ReuniaoListadaAggregate>>> Handle(ListarReunioesQuery request, CancellationToken cancellationToken)
    {
        var validacao = await validator.ValidateAsync(request, cancellationToken);
        if (!validacao.IsValid)
        {
            return new Resultado<ListaValueObject<ReuniaoListadaAggregate>>.Invalido(
                validacao.Errors.Select(erro => erro.ErrorMessage).ToArray());
        }

        var dados = await consultas.ListarReunioesAsync(request.PlantaId, request.Nivel, request.Paginacao, cancellationToken);
        return new Resultado<ListaValueObject<ReuniaoListadaAggregate>>.Sucesso(dados);
    }
}
