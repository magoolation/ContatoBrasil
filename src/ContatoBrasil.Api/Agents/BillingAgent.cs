using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace ContatoBrasil.Api.Agents;

public static class BillingAgent
{
    public const string Name = "billing";
    public const string Description = "Especialista em faturamento, segunda via e cobrança.";

    /// <summary>
    /// Na branch 04-mcp, as tools de billing deixam de ser classes locais e
    /// passam a vir do MCP Server (McpClientTool : AIFunction).
    /// </summary>
    public static AIAgent Create(IChatClient chatClient, IEnumerable<McpClientTool> mcpTools)
    {
        // O MCP server expõe os métodos em snake_case.
        var tools = mcpTools
            .Where(t => t.Name is "consultar_fatura" or "emitir_segunda_via")
            .Cast<AIFunction>()
            .ToArray();

        return new ChatClientAgent(chatClient, new ChatClientAgentOptions
        {
            Name = Name,
            Description = Description,
            ChatOptions = new ChatOptions
            {
                Instructions = BillingPrompts.System,
                Tools = tools
            }
        });
    }
}
