using FluentValidation;

namespace CRDigital.Application.Features.Reunioes.Queries.ListarReunioes;

public class ListarReunioesValidator : AbstractValidator<ListarReunioesQuery>
{
    public ListarReunioesValidator()
    {
        RuleFor(q => q.PlantaId).GreaterThan(0).WithMessage("Informe uma planta positiva.");
        RuleFor(q => q.Nivel).Matches(@"^N[1-5]\z").WithMessage("Informe um nível de N1 a N5.");
    }
}
