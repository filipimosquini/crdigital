using CRDigital.Application.Features.Dashboard.Queries;
using CRDigital.Application.Features.Escalonamentos.Queries;
using CRDigital.Application.Features.Piaps.Queries;
using CRDigital.Application.Features.Reunioes.Queries.ListarReunioes;
using CRDigital.Application.Features.Reunioes.Queries.ResumirReuniao;
using CRDigital.Application.Features.Saude.Queries;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Dashboards;
using CRDigital.Core.Entities.Escalonamentos;
using CRDigital.Core.Entities.Piaps;
using CRDigital.Core.Entities.Reunioes;
using CRDigital.Core.Entities.Saude.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CRDigital.Controllers;

public class ConsultasController(ISender sender) : MainController(sender)
{
    [HttpGet("health")]
    public Task<ActionResult<SaudeValueObject>> VerificarSaude(CancellationToken ct)
    {
        return Executar(new VerificarSaudeQuery(), ct);
    }

    [HttpGet("api/reunioes")]
    public Task<ActionResult<ListaValueObject<ReuniaoListadaAggregate>>> ListarReunioes(int? plantaId, string? nivel, [FromQuery] PaginacaoValueObject paginacao, CancellationToken ct)
    {
        return Executar(new ListarReunioesQuery(plantaId, nivel, paginacao), ct);
    }

    [HttpGet("api/dashboard/{plantaId}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<DashboardAggregate>> ConsultarDashboard(int plantaId, [FromQuery] PaginacaoValueObject paginacao, CancellationToken ct)
    {
        return Executar(new ConsultarDashboardQuery(plantaId, paginacao), ct);
    }

    [HttpGet("api/piaps")]
    public Task<ActionResult<ListaValueObject<PiapAggregate>>> ListarPiaps([FromQuery] PaginacaoValueObject paginacao, CancellationToken ct)
    {
        return Executar(new ListarPiapsQuery(paginacao), ct);
    }

    [HttpGet("api/escalonamentos")]
    public Task<ActionResult<ListaValueObject<EscalonamentoAggregate>>> ListarEscalonamentos([FromQuery] PaginacaoValueObject paginacao, CancellationToken ct)
    {
        return Executar(new ListarEscalonamentosQuery(paginacao), ct);
    }

    [HttpGet("api/reunioes/{id}/resumo")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<ResumoAggregate>> ResumirReuniao(long id, [FromQuery] PaginacaoValueObject paginacao, CancellationToken ct)
    {
        return Executar(new ResumirReuniaoQuery(id, paginacao), ct);
    }
}
