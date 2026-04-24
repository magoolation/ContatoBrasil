using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;

namespace ContatoBrasil.Api.Workflows;

/// <summary>
/// Monta o workflow de handoff: o triador escuta primeiro e pode repassar
/// para qualquer um dos três especialistas; cada especialista pode devolver
/// para o triador caso a intenção mude.
/// </summary>
public static class AtendimentoWorkflow
{
    public static Workflow Build(AIAgent triador, AIAgent billing, AIAgent tecnico, AIAgent fidelizacao)
    {
        return AgentWorkflowBuilder
            .CreateHandoffBuilderWith(triador)
            .WithHandoffs(triador, [billing, tecnico, fidelizacao])
            .WithHandoffs([billing, tecnico, fidelizacao], triador)
            .Build();
    }
}
