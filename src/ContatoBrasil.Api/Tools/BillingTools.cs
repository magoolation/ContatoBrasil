using System.ComponentModel;
using ContatoBrasil.Fakes;

namespace ContatoBrasil.Api.Tools;

/// <summary>
/// Tools do BillingAgent. São funções simples; o Agent Framework as converte
/// em <c>AIFunction</c> via <c>AIFunctionFactory.Create(method)</c>, e cada
/// chamada chega aqui com os argumentos já deserializados.
/// </summary>
public sealed class BillingTools(InMemoryCrm crm)
{
    [Description("Consulta a fatura vigente (ou de um mês específico) de um cliente da Contato Brasil.")]
    public FaturaDto? ConsultarFatura(
        [Description("CPF do cliente, apenas dígitos (11 caracteres).")] string cpf,
        [Description("Mês de referência (1-12). Omita para pegar a fatura mais recente.")] int? mesReferencia = null)
    {
        var f = crm.ConsultarFatura(cpf, mesReferencia);
        return f is null
            ? null
            : new FaturaDto(
                f.Cpf,
                $"{f.AnoReferencia:0000}-{f.MesReferencia:00}",
                f.Valor,
                f.Vencimento.ToString("yyyy-MM-dd"),
                f.Status.ToString(),
                f.LinkBoleto);
    }

    [Description("Emite a segunda via de uma fatura já existente. Gera um novo vencimento.")]
    public FaturaDto? EmitirSegundaVia(
        [Description("CPF do cliente, apenas dígitos.")] string cpf,
        [Description("Mês de referência da fatura original (1-12).")] int mesReferencia)
    {
        var f = crm.EmitirSegundaVia(cpf, mesReferencia);
        return f is null
            ? null
            : new FaturaDto(
                f.Cpf,
                $"{f.AnoReferencia:0000}-{f.MesReferencia:00}",
                f.Valor,
                f.Vencimento.ToString("yyyy-MM-dd"),
                f.Status.ToString(),
                f.LinkBoleto);
    }
}

public sealed record FaturaDto(
    string Cpf,
    string Referencia,
    decimal Valor,
    string Vencimento,
    string Status,
    string LinkBoleto);
