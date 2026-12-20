using CRDigital.Application.Common;
using CRDigital.Core.Entities.Saude.ValueObjects;
using MediatR;

namespace CRDigital.Application.Features.Saude.Queries;

public record VerificarSaudeQuery() : IRequest<Resultado<SaudeValueObject>>;
