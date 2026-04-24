using ContatoBrasil.Api.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace ContatoBrasil.Api.Agents;

public static class FidelizacaoAgent
{
    public const string Name = "fidelizacao";
    public const string Description = "Retenção e fidelização — simula ofertas, aplica descontos e cancela contratos.";

    public static AIAgent Create(IChatClient chatClient, FidelizacaoTools tools)
    {
        AIFunction simular = AIFunctionFactory.Create(tools.SimularRetencao);
        // Aplicar desconto e cancelar contrato são ações sensíveis: envolvidas
        // em ApprovalRequiredAIFunction, o framework pausa o workflow e emite
        // um RequestInfoEvent com ToolApprovalRequestContent. A Api captura,
        // enfileira e destrava com run.SendResponseAsync apenas quando o
        // atendente aprova.
        AIFunction aplicar = new ApprovalRequiredAIFunction(
            AIFunctionFactory.Create(tools.AplicarDesconto));
        AIFunction cancelar = new ApprovalRequiredAIFunction(
            AIFunctionFactory.Create(tools.CancelarContrato));

        return new ChatClientAgent(chatClient, new ChatClientAgentOptions
        {
            Name = Name,
            Description = Description,
            ChatOptions = new ChatOptions
            {
                Instructions = FidelizacaoPrompts.System,
                Tools = [simular, aplicar, cancelar]
            }
        });
    }
}
