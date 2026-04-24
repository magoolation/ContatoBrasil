using ContatoBrasil.Fakes;
using FluentAssertions;
using Xunit;

namespace ContatoBrasil.Api.Tests;

public sealed class Fakes_Tests
{
    [Fact]
    public void InMemoryCrm_semeia_50_clientes()
    {
        var crm = new InMemoryCrm();
        crm.Todos().Count.Should().Be(50);
    }

    [Fact]
    public void ConsultarFatura_retorna_ultima_fatura_quando_mes_eh_omitido()
    {
        var crm = new InMemoryCrm();
        var cliente = crm.Todos().First();
        var fatura = crm.ConsultarFatura(cliente.Cpf);
        fatura.Should().NotBeNull();
        fatura!.Cpf.Should().Be(cliente.Cpf);
    }

    [Fact]
    public void EmitirSegundaVia_reemite_boleto_com_link_novo()
    {
        var crm = new InMemoryCrm();
        var cliente = crm.Todos().First();
        var fatura = crm.ConsultarFatura(cliente.Cpf)!;
        var reemitida = crm.EmitirSegundaVia(cliente.Cpf, fatura.MesReferencia)!;
        reemitida.LinkBoleto.Should().Contain("reissue=1");
    }

    [Fact]
    public void SimularRetencao_oferece_tres_opcoes()
    {
        var crm = new InMemoryCrm();
        var cliente = crm.Todos().First();
        var ofertas = crm.SimularRetencao(cliente.Cpf);
        ofertas.Should().HaveCount(3);
    }

    [Fact]
    public void CancelarContrato_marca_cliente_como_cancelado()
    {
        var crm = new InMemoryCrm();
        var cliente = crm.Todos().First();
        crm.CancelarContrato(cliente.Cpf, "Custo alto");
        crm.EstaCancelado(cliente.Cpf).Should().BeTrue();
    }
}
