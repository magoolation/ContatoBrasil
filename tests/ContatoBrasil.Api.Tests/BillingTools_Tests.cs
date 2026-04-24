using ContatoBrasil.Api.Tools;
using ContatoBrasil.Fakes;
using FluentAssertions;
using Xunit;

namespace ContatoBrasil.Api.Tests;

/// <summary>
/// Valida que os DTOs das tools de faturamento casam com o shape que o agente
/// espera (nome legível, datas em ISO, link do boleto). É um teste offline —
/// não depende de chamada real ao LLM.
/// </summary>
public sealed class BillingTools_Tests
{
    private static (InMemoryCrm crm, BillingTools tools) Build()
    {
        var crm = new InMemoryCrm();
        return (crm, new BillingTools(crm));
    }

    [Fact]
    public void ConsultarFatura_formata_referencia_como_YYYY_MM()
    {
        var (crm, tools) = Build();
        var cliente = crm.Todos().First();

        var dto = tools.ConsultarFatura(cliente.Cpf);

        dto.Should().NotBeNull();
        dto!.Referencia.Should().MatchRegex(@"^\d{4}-\d{2}$");
        dto.LinkBoleto.Should().StartWith("https://");
    }

    [Fact]
    public void ConsultarFatura_retorna_null_para_cpf_desconhecido()
    {
        var (_, tools) = Build();
        tools.ConsultarFatura("99999999999").Should().BeNull();
    }

    [Fact]
    public void EmitirSegundaVia_retorna_link_com_reissue_quando_fatura_existe()
    {
        var (crm, tools) = Build();
        var cliente = crm.Todos().First();
        var fatura = crm.ConsultarFatura(cliente.Cpf)!;

        var reemitida = tools.EmitirSegundaVia(cliente.Cpf, fatura.MesReferencia);

        reemitida.Should().NotBeNull();
        reemitida!.LinkBoleto.Should().Contain("reissue=1");
    }
}
