using ContatoBrasil.Api.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace ContatoBrasil.Api.Agents;

/// <summary>
/// Factory do BillingAgent. Composição clássica do Agent Framework 1.x:
/// <c>new ChatClientAgent(IChatClient, ChatClientAgentOptions)</c>, onde o
/// system prompt vai em <c>ChatOptions.Instructions</c> e as tools em
/// <c>ChatOptions.Tools</c>.
/// </summary>
public static class BillingAgent
{
    public const string Name = "billing";
    public const string Description = "Especialista em faturamento, segunda via e cobrança.";

    public static AIAgent Create(IChatClient chatClient, BillingTools tools)
    {
        AIFunction consultar = AIFunctionFactory.Create(tools.ConsultarFatura);
        AIFunction emitir    = AIFunctionFactory.Create(tools.EmitirSegundaVia);

        return new ChatClientAgent(chatClient, new ChatClientAgentOptions
        {
            Name = Name,
            Description = Description,
            ChatOptions = new ChatOptions
            {
                Instructions = BillingPrompts.System,
                Tools = [consultar, emitir]
            }
        });
    }
}
