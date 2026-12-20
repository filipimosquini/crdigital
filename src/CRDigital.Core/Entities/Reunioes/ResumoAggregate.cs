using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Dashboards.ValueObjects;
using CRDigital.Core.Entities.Piaps;
using CRDigital.Core.Entities.Planos;
using CRDigital.Core.Entities.Reunioes.ValueObjects;

using CRDigital.Core.Entities.Reunioes.DTOs;

namespace CRDigital.Core.Entities.Reunioes;

public record ResumoAggregate(ReuniaoAggregate Reuniao, ParticipanteValueObject[] Participantes, PilarValueObject[] Pilares,
    MedicaoValueObject[] Indicadores, PlanoAggregate[] PlanosAcao, PiapAggregate[] Piaps, ComentarioValueObject[] Comentarios,
    TotaisResumoDto Totais, int Pagina, int TamanhoPagina)
{
    public long TempoTotalPilaresSegundos => Totais.TempoTotalPilaresSegundos;
}
