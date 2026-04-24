using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace ContatoBrasil.Api.Agents;

/// <summary>
/// Triador — agente sem tools. O <c>AgentWorkflowBuilder</c> injeta tools
/// <c>handoff_to_*</c> automaticamente para cada especialista registrado via
/// <c>WithHandoff</c>/<c>WithHandoffs</c>.
/// </summary>
public static class TriadorAgent
{
    public const string Name = "triador";
    public const string Description = "Triador — identifica intenção e roteia para o especialista adequado.";

    public static AIAgent Create(IChatClient chatClient)
    {
        return new ChatClientAgent(chatClient, new ChatClientAgentOptions
        {
            Name = Name,
            Description = Description,
            ChatOptions = new ChatOptions
            {
                Instructions = TriadorPrompts.System
            }
        });
    }
}
