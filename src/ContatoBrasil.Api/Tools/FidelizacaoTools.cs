using System.ComponentModel;
using ContatoBrasil.Fakes;

namespace ContatoBrasil.Api.Tools;

public sealed class FidelizacaoTools(InMemoryCrm crm)
{
    [Description("Lista ofertas de retenção disponíveis para o cliente (descontos, upgrade, bônus).")]
    public IReadOnlyList<OfertaDto> SimularRetencao(
        [Description("CPF do cliente, 11 dígitos.")] string cpf)
    {
        return crm.SimularRetencao(cpf)
            .Select(o => new OfertaDto(o.CodigoOferta, o.Descricao, o.PercentualDesconto, o.DuracaoMeses))
            .ToList();
    }

    [Description("Aplica uma oferta de desconto já simulada ao plano do cliente. Retorna a nova mensalidade.")]
    public ResultadoDescontoDto AplicarDesconto(
        [Description("CPF do cliente, 11 dígitos.")] string cpf,
        [Description("Código da oferta (ex: RET20, RET30-12, UP-FIBRA).")] string codigoOferta)
    {
        var r = crm.AplicarDesconto(cpf, codigoOferta);
        return new ResultadoDescontoDto(
            r.Cpf, r.CodigoOferta, r.NovaMensalidade, r.VigenciaInicio.ToString("yyyy-MM-dd"));
    }

    [Description("Cancela o contrato do cliente. Retorna o protocolo e a data efetiva do cancelamento.")]
    public ResultadoCancelamentoDto CancelarContrato(
        [Description("CPF do cliente, 11 dígitos.")] string cpf,
        [Description("Motivo declarado pelo cliente.")] string motivo)
    {
        var r = crm.CancelarContrato(cpf, motivo);
        return new ResultadoCancelamentoDto(
            r.Cpf, r.Protocolo, r.Motivo, r.DataEfetiva.ToString("yyyy-MM-dd"));
    }
}

public sealed record OfertaDto(string CodigoOferta, string Descricao, decimal PercentualDesconto, int DuracaoMeses);
public sealed record ResultadoDescontoDto(string Cpf, string CodigoOferta, decimal NovaMensalidade, string VigenciaInicio);
public sealed record ResultadoCancelamentoDto(string Cpf, string Protocolo, string Motivo, string DataEfetiva);
