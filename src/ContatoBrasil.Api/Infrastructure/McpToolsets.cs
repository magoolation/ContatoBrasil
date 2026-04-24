using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace ContatoBrasil.Api.Infrastructure;

/// <summary>
/// Conecta ao MCP Server e expõe as tools descobertas como <see cref="AIFunction"/>.
/// <see cref="McpClientTool"/> já herda de <see cref="AIFunction"/>, então a integração
/// com o Agent Framework é direta: <c>ChatOptions.Tools = [.. mcpTools]</c>.
/// </summary>
public sealed class McpToolsets : IAsyncDisposable
{
    private readonly McpClient _client;

    public IReadOnlyList<McpClientTool> AllTools { get; }

    private McpToolsets(McpClient client, IReadOnlyList<McpClientTool> tools)
    {
        _client = client;
        AllTools = tools;
    }

    /// <summary>Retorna só as tools cujos nomes estão na lista (permite decompor por agente).</summary>
    public IReadOnlyList<McpClientTool> ForAgent(params string[] names) =>
        AllTools.Where(t => names.Contains(t.Name, StringComparer.OrdinalIgnoreCase)).ToList();

    public static async Task<McpToolsets> CreateAsync(IConfiguration config, ILogger logger, CancellationToken ct = default)
    {
        var mcpUrl = config["MCP_URL"] ?? Environment.GetEnvironmentVariable("MCP_URL") ?? "http://localhost:5480";
        var endpoint = new Uri(mcpUrl.TrimEnd('/'));

        logger.LogInformation("conectando no MCP Server em {Endpoint}", endpoint);

        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = endpoint,
            TransportMode = HttpTransportMode.StreamableHttp,
            ConnectionTimeout = TimeSpan.FromSeconds(30)
        });

        var client = await McpClient.CreateAsync(transport, cancellationToken: ct);
        var tools = await client.ListToolsAsync(cancellationToken: ct);

        logger.LogInformation("{Count} tools MCP descobertas: {Names}",
            tools.Count, string.Join(", ", tools.Select(t => t.Name)));

        return new McpToolsets(client, tools.ToList());
    }

    public ValueTask DisposeAsync() => _client.DisposeAsync();
}
