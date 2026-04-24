using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ContatoBrasil.Api.Endpoints;

public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/", () => Results.Ok(new
        {
            service = "ContatoBrasil.Api",
            branch = "main",
            note = "Sem IA nesta branch. Confira 01-tools, 02-handoff, 03-human-in-loop, 04-mcp."
        }));

        // Echo placeholder — substituído em 01-tools por um BillingAgent real.
        app.MapPost("/chat/{conversationId}", async (string conversationId, ChatRequest req) =>
        {
            await Task.CompletedTask;
            return Results.Ok(new ChatReply(
                ConversationId: conversationId,
                Reply: $"(main sem IA) Você disse: {req.Message}"));
        });

        return app;
    }
}

public sealed record ChatRequest(string Message);
public sealed record ChatReply(string ConversationId, string Reply);
