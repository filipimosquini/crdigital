using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Dashboards;
using CRDigital.Core.Entities.Escalonamentos;
using CRDigital.Core.Entities.Piaps;
using CRDigital.Core.Entities.Reunioes;
using CRDigital.Core.Entities.Saude.ValueObjects;

namespace CRDigital.Core.Interfaces;

public interface IConsultas
{
    Task<SaudeValueObject> VerificarSaudeAsync(CancellationToken ct);
    Task<ListaValueObject<ReuniaoListadaAggregate>> ListarReunioesAsync(int? plantaId, string? nivel, PaginacaoValueObject paginacao, CancellationToken ct);
    Task<DashboardAggregate?> ConsultarDashboardAsync(int plantaId, PaginacaoValueObject paginacao, CancellationToken ct);
    Task<ListaValueObject<PiapAggregate>> ListarPiapsAsync(PaginacaoValueObject paginacao, CancellationToken ct);
    Task<ListaValueObject<EscalonamentoAggregate>> ListarEscalonamentosAsync(PaginacaoValueObject paginacao, CancellationToken ct);
    Task<ResumoAggregate?> ResumirReuniaoAsync(long id, PaginacaoValueObject paginacao, CancellationToken ct);
}
