using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace ContatoBrasil.Api.Agents;

public static class TecnicoAgent
{
    public const string Name = "tecnico";
    public const string Description = "Suporte técnico: diagnóstico de conexão e agendamento de visita.";

    public static AIAgent Create(IChatClient chatClient, IEnumerable<McpClientTool> mcpTools)
    {
        // O MCP server expõe os métodos em snake_case.
        var tools = mcpTools
            .Where(t => t.Name is "diagnosticar_conexao" or "agendar_tecnico" or "abrir_protocolo")
            .Cast<AIFunction>()
            .ToArray();

        return new ChatClientAgent(chatClient, new ChatClientAgentOptions
        {
            Name = Name,
            Description = Description,
            ChatOptions = new ChatOptions
            {
                Instructions = TecnicoPrompts.System,
                Tools = tools
            }
        });
    }
}
