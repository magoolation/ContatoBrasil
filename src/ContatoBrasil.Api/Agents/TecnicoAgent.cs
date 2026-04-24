using ContatoBrasil.Api.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace ContatoBrasil.Api.Agents;

public static class TecnicoAgent
{
    public const string Name = "tecnico";
    public const string Description = "Suporte técnico: diagnóstico de conexão e agendamento de visita.";

    public static AIAgent Create(IChatClient chatClient, TecnicoTools tools)
    {
        AIFunction diagnostico = AIFunctionFactory.Create(tools.DiagnosticarConexao);
        AIFunction agendamento = AIFunctionFactory.Create(tools.AgendarTecnico);

        return new ChatClientAgent(chatClient, new ChatClientAgentOptions
        {
            Name = Name,
            Description = Description,
            ChatOptions = new ChatOptions
            {
                Instructions = TecnicoPrompts.System,
                Tools = [diagnostico, agendamento]
            }
        });
    }
}
