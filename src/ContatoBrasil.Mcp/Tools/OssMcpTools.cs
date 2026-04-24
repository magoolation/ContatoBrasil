using System.ComponentModel;
using ContatoBrasil.Fakes;
using ModelContextProtocol.Server;

namespace ContatoBrasil.Mcp.Tools;

[McpServerToolType]
public sealed class OssMcpTools(InMemoryOss oss)
{
    [McpServerTool, Description("Abre um protocolo no OSS (ordem de serviço) com categoria livre.")]
    public ProtocoloDto AbrirProtocolo(
        [Description("CPF do cliente.")] string cpf,
        [Description("Categoria do chamado: troubleshoot, visita, cobranca...")] string categoria)
    {
        var p = oss.AbrirProtocolo(cpf, categoria);
        return ProtocoloDto.From(p);
    }

    [McpServerTool, Description("Consulta o status de um protocolo OSS.")]
    public ProtocoloDto? ConsultarProtocolo(
        [Description("Número do protocolo, ex: PROT-1234567.")] string protocolo)
    {
        var p = oss.Consultar(protocolo);
        return p is null ? null : ProtocoloDto.From(p);
    }
}

public sealed record ProtocoloDto(string Protocolo, string Cpf, string Abertura, string Status, string Categoria)
{
    public static ProtocoloDto From(ProtocoloOss p) =>
        new(p.Protocolo, p.Cpf, p.Abertura.ToString("yyyy-MM-ddTHH:mm:ssZ"), p.Status, p.Categoria);
}
