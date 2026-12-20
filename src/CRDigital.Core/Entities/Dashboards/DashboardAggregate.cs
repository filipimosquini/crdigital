using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Dashboards.ValueObjects;

namespace CRDigital.Core.Entities.Dashboards;

public record DashboardAggregate(PlantaValueObject Planta, SnapshotAggregate[] Snapshots, MedicaoValueObject[] Kpis,
    int Total, int Pagina, int TamanhoPagina);
