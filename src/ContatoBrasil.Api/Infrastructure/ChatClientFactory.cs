using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;

namespace ContatoBrasil.Api.Infrastructure;

/// <summary>
/// Constrói o <see cref="IChatClient"/> central da Api. Em dev fala com o
/// GitHub Models (endpoint OpenAI-compatível); em prod troca o provider — a
/// assinatura <see cref="IChatClient"/> continua a mesma, então o
/// <see cref="Microsoft.Agents.AI.ChatClientAgent"/> não sabe quem está por trás.
/// </summary>
public static class ChatClientFactory
{
    public static IChatClient CreateFromConfig(IConfiguration config)
    {
        var provider = config["ContatoBrasil:ModelProvider"] ?? "github";
        return provider.ToLowerInvariant() switch
        {
            "github" => CreateGitHubModels(config),
            _ => throw new InvalidOperationException(
                $"Provider '{provider}' não suportado ainda. Ajuste Infrastructure/ChatClientFactory.cs."),
        };
    }

    private static IChatClient CreateGitHubModels(IConfiguration config)
    {
        var token = config["GITHUB_TOKEN"]
            ?? throw new InvalidOperationException(
                "GITHUB_TOKEN não definido. Rode: dotnet user-secrets --project src/ContatoBrasil.AppHost set Parameters:github-token <seu-PAT>");
        var model = config["GITHUB_MODEL"] ?? "gpt-4o-mini";
        var endpoint = config["GITHUB_ENDPOINT"] ?? "https://models.inference.ai.azure.com";

        var options = new OpenAIClientOptions { Endpoint = new Uri(endpoint) };
        var openAi = new OpenAIClient(new ApiKeyCredential(token), options);

        // GetChatClient → ChatClient (SDK OpenAI). AsIChatClient → abstração MEAI.
        return openAi.GetChatClient(model).AsIChatClient();
    }
}
