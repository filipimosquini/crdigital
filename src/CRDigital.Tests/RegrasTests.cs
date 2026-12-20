using System.Text.Json;
using CRDigital.Application.Features.Dashboard.Queries;
using CRDigital.Application.Features.Reunioes.Queries.ListarReunioes;
using CRDigital.Application.Features.Reunioes.Queries.ResumirReuniao;
using CRDigital.Controllers;
using CRDigital.Core.Entities.Compartilhado.ValueObjects;
using CRDigital.Core.Entities.Dashboards;
using CRDigital.Core.Entities.Dashboards.Service;
using CRDigital.Core.Entities.Dashboards.ValueObjects;
using CRDigital.Core.Entities.Reunioes;
using CRDigital.Core.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace CRDigital.Tests;

public class RegrasTests
{
    [Theory]
    [InlineData("Delay", 4, 4, 8, "VERDE")]
    [InlineData("Delay", 8, 4, 8, "AMARELO")]
    [InlineData("Delay", 8.01, 4, 8, "VERMELHO")]
    [InlineData("Speed Loss", 5.01, 5, 10, "AMARELO")]
    [InlineData("Waste", 2.5, 2.5, 5, "VERDE")]
    [InlineData("OEE", 85, 85, 75, "VERDE")]
    [InlineData("OEE", 75, 85, 75, "AMARELO")]
    [InlineData("OEE", 74.99, 85, 75, "VERMELHO")]
    public void ClassificaNosLimites(string nome, double valor, double verde, double amarelo, string esperado)
    {
        Assert.Equal(esperado, IndicadoresService.Cor(nome, valor, verde, amarelo));
    }

    [Fact]
    public void NaoInventaCorSemLeituraOuLimites()
    {
        Assert.Null(IndicadoresService.Cor("OEE", null, 85, 75));
        Assert.Null(IndicadoresService.Cor("Waste", 1, null, 5));
    }

    [Theory]
    [InlineData("4.49", 4.49, "VERDE")]
    [InlineData("0", 0, "VERDE")]
    [InlineData("11,5", 11.5, "VERMELHO")]
    [InlineData("NaN", 7.05, "AMARELO")]
    [InlineData(null, 7.05, "AMARELO")]
    public void PreservaAuditoriaEUsaValorEfetivo(string? ajuste, double esperado, string cor)
    {
        var payload = JsonSerializer.SerializeToElement(new { valor_original = 7.01, justificativa = "Falha" });
        var leitura = new MedicaoValueObject(2, 2, "Speed Loss", "%", new DateOnly(2026, 10, 22),
            7.05, 6.98, ajuste, "OVERRIDE_MANUAL", 10, "DIA", 5, 10, payload);
        Assert.Equal(7.01, leitura.ValorOriginal);
        Assert.Equal("Falha", leitura.Justificativa);
        Assert.Equal(7.05, leitura.Real);
        Assert.Equal(esperado, leitura.ValorEfetivo);
        Assert.Equal(cor, leitura.Semaforo);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(1, null)]
    [InlineData(null, "N1")]
    [InlineData(2, "N2")]
    [InlineData(2, "N3")]
    [InlineData(2, "N4")]
    [InlineData(2, "N5")]
    public void AceitaFiltrosOpcionais(int? planta, string? nivel)
    {
        var validator = new ListarReunioesValidator();
        Assert.True(validator.Validate(new ListarReunioesQuery(planta, nivel, new())).IsValid);
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, "N0")]
    [InlineData(1, "N6")]
    [InlineData(1, "N11")]
    public async Task RejeitaFiltroAntesDeConsultarBanco(int planta, string? nivel)
    {
        var consultas = new Mock<IConsultas>(MockBehavior.Strict);
        var handler = new ListarReunioesHandler(consultas.Object, new ListarReunioesValidator());
        var query = new ListarReunioesQuery(planta, nivel, new());
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(query, default)).Returns(() => handler.Handle(query, default));
        var resposta = await new ConsultasController(sender.Object).ListarReunioes(planta, nivel, new(), default);
        var erro = Assert.IsType<BadRequestObjectResult>(resposta.Result);
        var mensagem = planta == 0 ? "Informe uma planta positiva." : "Informe um nível de N1 a N5.";
        Assert.Equal(mensagem, JsonSerializer.SerializeToElement(erro.Value).GetProperty("erros")[0].GetString());
        consultas.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ReuniaoAusenteRetorna404ComIdentificador()
    {
        var sender = new Mock<ISender>(MockBehavior.Strict);
        var query = new ResumirReuniaoQuery(123, new());
        var handler = new ResumirReuniaoHandler(Mock.Of<IConsultas>());
        sender.Setup(s => s.Send(query, default)).Returns(() => handler.Handle(query, default));
        var result = await new ConsultasController(sender.Object).ResumirReuniao(123, new(), default);
        var erro = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal("Reunião 123 não encontrada.", JsonSerializer.SerializeToElement(erro.Value).GetProperty("erro").GetString());
    }

    [Fact]
    public async Task DashboardRetorna404OuDadosDaPlanta()
    {
        var banco = new Mock<IConsultas>();
        var handler = new ConsultarDashboardHandler(banco.Object);
        var query = new ConsultarDashboardQuery(12, new());
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(query, default)).Returns(() => handler.Handle(query, default));
        var controller = new ConsultasController(sender.Object);
        var ausente = await controller.ConsultarDashboard(12, new(), default);
        var erro = Assert.IsType<NotFoundObjectResult>(ausente.Result);
        Assert.Equal("Planta 12 não encontrada.", JsonSerializer.SerializeToElement(erro.Value).GetProperty("erro").GetString());

        var dados = new DashboardAggregate(new PlantaValueObject(12, "Teste", "T"), [], [], 0, 1, 50);
        banco.Setup(b => b.ConsultarDashboardAsync(12, query.Paginacao, default)).ReturnsAsync(dados);
        var presente = await controller.ConsultarDashboard(12, new(), default);
        Assert.Same(dados, Assert.IsType<OkObjectResult>(presente.Result).Value);
    }

    [Fact]
    public void MantemTempoTotalMesmoComUmPilarNaPagina()
    {
        var planta = new PlantaValueObject(1, "Teste", "T");
        var reuniao = new ReuniaoAggregate(1, 1, planta, "N1", default, null, null, null, null, 90, null, null);
        var resumo = new ResumoAggregate(reuniao, [], [new(2, "B", 2, 60, null)],
            [], [], [], [], new(0, 2, 0, 0, 0, 0, 75), 2, 1);
        Assert.Equal(75, resumo.TempoTotalPilaresSegundos);
    }
}
