using System.Collections.Concurrent;
using ContatoBrasil.Api.Agents;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Agents.AI;

namespace ContatoBrasil.Api.Endpoints;

public static class ChatEndpoints
{
    // Uma AgentSession por conversationId mantém o histórico em memória do
    // processo. Persistência (Postgres) entra numa branch posterior.
    private static readonly ConcurrentDictionary<string, AgentSession> Sessions = new();

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/", () => Results.Ok(new
        {
            service = "ContatoBrasil.Api",
            branch = "01-tools",
            agents = new[] { BillingAgent.Name }
        }));

        app.MapPost("/chat/{conversationId}", async (
            string conversationId,
            [FromBody] ChatRequest req,
            [FromKeyedServices(BillingAgent.Name)] AIAgent billing,
            CancellationToken ct) =>
        {
            var session = Sessions.TryGetValue(conversationId, out var existing)
                ? existing
                : Sessions.GetOrAdd(conversationId, _ => billing.CreateSessionAsync(ct).AsTask().GetAwaiter().GetResult());

            var response = await billing.RunAsync(req.Message, session, cancellationToken: ct);

            return Results.Ok(new ChatReply(
                ConversationId: conversationId,
                Reply: response.Text,
                Agent: BillingAgent.Name));
        });

        return app;
    }
}

public sealed record ChatRequest(string Message);
public sealed record ChatReply(string ConversationId, string Reply, string Agent);
