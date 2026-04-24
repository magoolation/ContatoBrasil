using System.Collections.Concurrent;

namespace ContatoBrasil.Fakes;

/// <summary>
/// OSS fake — tracking de ordens de serviço / protocolos técnicos.
/// Reutilizado pelo Api nas branches 01-03; migrado para o MCP Server em 04-mcp.
/// </summary>
public sealed class InMemoryOss
{
    private readonly ConcurrentDictionary<string, ProtocoloOss> _protocolos = new();
    private readonly Random _random = new(7);

    public ProtocoloOss AbrirProtocolo(string cpf, string categoria)
    {
        var proto = $"PROT-{_random.Next(1_000_000, 9_999_999)}";
        var registro = new ProtocoloOss(proto, cpf, DateTime.UtcNow, "Aberto", categoria);
        _protocolos[proto] = registro;
        return registro;
    }

    public ProtocoloOss? Consultar(string protocolo) =>
        _protocolos.TryGetValue(protocolo, out var p) ? p : null;

    public IReadOnlyList<ProtocoloOss> ListarDoCliente(string cpf) =>
        _protocolos.Values.Where(p => p.Cpf == cpf).ToList();
}
