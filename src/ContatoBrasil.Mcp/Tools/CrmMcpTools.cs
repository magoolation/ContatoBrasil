using System.ComponentModel;
using ContatoBrasil.Fakes;
using ModelContextProtocol.Server;

namespace ContatoBrasil.Mcp.Tools;

/// <summary>
/// Tools de CRM expostas via MCP. Os nomes (Name) batem com os das tools locais
/// do Api em 01-03 — assim, na 04 o agente se comporta igual, só que a origem
/// das tools mudou.
/// </summary>
[McpServerToolType]
public sealed class CrmMcpTools(InMemoryCrm crm)
{
    [McpServerTool, Description("Consulta a fatura vigente (ou de um mês específico) de um cliente.")]
    public FaturaDto? ConsultarFatura(
        [Description("CPF do cliente, 11 dígitos.")] string cpf,
        [Description("Mês de referência (1-12). Omita para pegar a fatura mais recente.")] int? mesReferencia = null)
    {
        var f = crm.ConsultarFatura(cpf, mesReferencia);
        return f is null ? null : new FaturaDto(
            f.Cpf,
            $"{f.AnoReferencia:0000}-{f.MesReferencia:00}",
            f.Valor,
            f.Vencimento.ToString("yyyy-MM-dd"),
            f.Status.ToString(),
            f.LinkBoleto);
    }

    [McpServerTool, Description("Emite segunda via de uma fatura existente. Gera um novo vencimento.")]
    public FaturaDto? EmitirSegundaVia(
        [Description("CPF do cliente, 11 dígitos.")] string cpf,
        [Description("Mês de referência da fatura original (1-12).")] int mesReferencia)
    {
        var f = crm.EmitirSegundaVia(cpf, mesReferencia);
        return f is null ? null : new FaturaDto(
            f.Cpf,
            $"{f.AnoReferencia:0000}-{f.MesReferencia:00}",
            f.Valor,
            f.Vencimento.ToString("yyyy-MM-dd"),
            f.Status.ToString(),
            f.LinkBoleto);
    }

    [McpServerTool, Description("Diagnostica a conexão do cliente: status, sinal em dB, último incidente.")]
    public DiagnosticoDto DiagnosticarConexao(
        [Description("CPF do cliente, 11 dígitos.")] string cpf)
    {
        var d = crm.DiagnosticarConexao(cpf);
        return new DiagnosticoDto(
            d.Cpf,
            d.Status,
            d.SinalDb,
            d.UltimoIncidente?.ToString("yyyy-MM-ddTHH:mm:ssZ"));
    }

    [McpServerTool, Description("Agenda uma visita técnica. Retorna a janela de atendimento.")]
    public AgendamentoDto AgendarTecnico(
        [Description("CPF do cliente, 11 dígitos.")] string cpf,
        [Description("Data desejada (ISO 8601).")] DateTime data,
        [Description("Turno desejado: 'manhã' ou 'tarde'.")] string turno)
    {
        var a = crm.AgendarTecnico(cpf, data, turno);
        return new AgendamentoDto(a.Protocolo, a.DataJanela.ToString("yyyy-MM-ddTHH:mm:ssZ"), a.Turno);
    }
}

public sealed record FaturaDto(string Cpf, string Referencia, decimal Valor, string Vencimento, string Status, string LinkBoleto);
public sealed record DiagnosticoDto(string Cpf, string Status, double SinalDb, string? UltimoIncidente);
public sealed record AgendamentoDto(string Protocolo, string Janela, string Turno);
