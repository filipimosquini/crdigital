using CRDigital.Core.Entities.Dashboards;
using CRDigital.Core.Entities.Piaps;
using CRDigital.Core.Entities.Reunioes;
using CRDigital.Core.Interfaces;
using CRDigital.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CRDigital.Tests;

public class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("CRDIGITAL_INTEGRACAO") != "1")
        {
            Skip = "Requer a massa fornecida e CRDIGITAL_INTEGRACAO=1.";
        }
    }
}

public class PostgresTests
{
    [PostgresFact]
    public async Task ConsultaMassaDoDesafio()
    {
        await using var services = new ServiceCollection().AddConsultas().BuildServiceProvider();
        var db = services.GetRequiredService<IConsultas>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = timeout.Token;
        Assert.Equal("ok", (await db.VerificarSaudeAsync(ct)).Status);
        var lista = await db.ListarReunioesAsync(null, null, new(), ct);
        Assert.Equal(20000, lista.Total);
        var item = lista.Itens.Single(r => r.Id == 2);
        // Valores conferidos diretamente nos CSVs da semente 20261130.
        Assert.Equal(5, item.PlantaId);
        Assert.Equal("N2", item.Nivel);
        Assert.Equal(4, item.TotalParticipantes);
        Assert.Equal(3, item.TotalPresentes);
        Assert.Equal(1, item.TotalPiaps);
        Assert.Equal(1, item.TotalPlanosAbertos);
        var planta = await db.ListarReunioesAsync(5, null, new(), ct);
        Assert.Equal(1755, planta.Total);
        Assert.All(planta.Itens, r => Assert.Equal(5, r.PlantaId));
        int[] totais = [9089, 4954, 3052, 1929, 976];
        for (var i = 0; i < totais.Length; i++)
        {
            var nivel = $"N{i + 1}";
            var porNivel = await db.ListarReunioesAsync(null, nivel, new(), ct);
            Assert.Equal(totais[i], porNivel.Total);
            Assert.All(porNivel.Itens, r => Assert.Equal(nivel, r.Nivel));
        }
        var filtradas = await db.ListarReunioesAsync(item.PlantaId, item.Nivel, new(), ct);
        Assert.Equal(398, filtradas.Total);
        Assert.Equal(50, filtradas.Itens.Count);
        Assert.All(filtradas.Itens, r => Assert.True(r.PlantaId == item.PlantaId && r.Nivel == item.Nivel));
        var segunda = await db.ListarReunioesAsync(item.PlantaId, item.Nivel, new(2, 10), ct);
        Assert.Equal(filtradas.Itens.Skip(10).Take(10), segunda.Itens);
        var vazia = await db.ListarReunioesAsync(item.PlantaId, item.Nivel, new(9), ct);
        Assert.Empty(vazia.Itens);
        Assert.Equal(398, vazia.Total);
        var resumo = Assert.IsType<ResumoAggregate>(await db.ResumirReuniaoAsync(item.Id, new(), ct));
        Assert.Equal(item.TotalParticipantes, resumo.Participantes.Length);
        Assert.Equal(item.TotalPresentes, resumo.Participantes.Count(p => p.Presente == true));
        Assert.Equal(item.TotalPiaps, resumo.Piaps.Length);
        Assert.Equal(item.TotalPlanosAbertos, resumo.PlanosAcao.Count(a =>
            a.Concluido == false && a.Status is not ("CANCELADO" or "CONCLUIDO")));
        Assert.Equal(6, resumo.Pilares.Length);
        Assert.Equal(1522, resumo.TempoTotalPilaresSegundos);
        Assert.Equal(resumo.Pilares.OrderBy(p => p.Ordem), resumo.Pilares);
        Assert.Contains(resumo.Indicadores, m => m.Id == 2 && m.ValorEfetivo == 4.49 && m.ValorOriginal == 7.05);
        Assert.Null(await db.ResumirReuniaoAsync(long.MaxValue, new(), ct));
        Assert.Null(await db.ConsultarDashboardAsync(int.MaxValue, new(), ct));
        var semVinculos = Assert.IsType<ResumoAggregate>(await db.ResumirReuniaoAsync(1, new(), ct));
        Assert.Empty(semVinculos.Piaps);
        Assert.Empty(semVinculos.PlanosAcao);
        Assert.Equal(2, semVinculos.Comentarios.Length);
        var painel = Assert.IsType<DashboardAggregate>(await db.ConsultarDashboardAsync(item.PlantaId, new(), ct));
        Assert.Equal(997, painel.Total);
        Assert.Equal(50, painel.Snapshots.Length);
        var recorte = await db.ResumirReuniaoAsync(item.Id, new(2, 1), ct);
        Assert.Equal(resumo.Pilares[1], Assert.Single(recorte!.Pilares));
        Assert.Equal(resumo.Totais, recorte.Totais);
        Assert.Equal(1522, recorte.TempoTotalPilaresSegundos);
        Assert.Empty(recorte.Piaps);
        Assert.All(painel.Snapshots, s =>
        {
            Assert.Equal(4, s.IndicesKpis.Length);
            var indicadores = s.IndicesKpis.Select(i => painel.Kpis[i]).ToArray();
            Assert.Equal(4, indicadores.Select(k => k.IndicadorId).Distinct().Count());
            Assert.All(indicadores, k => Assert.Equal(s.Periodo, k.Periodo));
        });
        Assert.True(painel.Kpis.Length < painel.Snapshots.Length * 4);
        Assert.Equal(painel.Kpis.Length, painel.Kpis.Select(k => System.Text.Json.JsonSerializer.Serialize(k)).Distinct().Count());
        var piaps = new Dictionary<long, PiapAggregate>();
        for (var pagina = 1; pagina <= 80; pagina++)
        {
            var lote = await db.ListarPiapsAsync(new(pagina, 100), ct);
            Assert.Equal(8000, lote.Total);
            Assert.Equal(100, lote.Itens.Count);
            foreach (var registro in lote.Itens)
            {
                piaps.Add(registro.Id, registro);
            }
        }
        Assert.Equal(8000, piaps.Count);
        Assert.All(piaps.Values, p => Assert.InRange(p.Comentarios.Length, 0, 5));
        Assert.Equal(item.Planta, resumo.Reuniao.Planta);
        Assert.Equal(item.Planta, painel.Planta);
        var piap = Assert.Single(resumo.Piaps);
        Assert.Equal(item.Id, piap.ReuniaoId);
        Assert.Equal(piaps[piap.Id].CriadoPor, piap.CriadoPor);
        Assert.Equal(piaps[piap.Id].Comentarios, piap.Comentarios);
        Assert.Equal(piaps[piap.Id].Escalonamentos, piap.Escalonamentos);
        var trilha = await db.ListarEscalonamentosAsync(new(), ct);
        Assert.Equal(13223, trilha.Total);
        var ultima = await db.ListarEscalonamentosAsync(new(133, 100), ct);
        Assert.Equal(23, ultima.Itens.Count);
        Assert.True(ultima.Itens.First().Id > trilha.Itens.Last().Id);
        var outroPainel = await db.ConsultarDashboardAsync(item.PlantaId, new(2, 1), ct);
        Assert.Equal(painel.Snapshots[1].Id, Assert.Single(outroPainel!.Snapshots).Id);
        Assert.All(trilha.Itens, e =>
        {
            Assert.Equal(piaps[e.PiapId].Problema, e.PiapResumo.Problema);
            Assert.Contains(piaps[e.PiapId].Escalonamentos, x => x.Id == e.Id);
            Assert.Equal(e.CampoEscalonadoId, e.EscalonamentoAnterior?.Id);
            if (e.EscalonamentoAnterior is not null)
            {
                Assert.Equal(e.PiapId, e.EscalonamentoAnterior.PiapId);
            }
        });
    }
}
