using System.Collections.Concurrent;
using System.Text;
using ContatoBrasil.Api.Agents;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace ContatoBrasil.Api.Endpoints;

public static class ChatEndpoints
{
    // Histórico de mensagens por conversa. O handoff workflow é stateless: cada
    // chamada passa a lista inteira e recebe a lista atualizada de volta via
    // WorkflowOutputEvent.
    private static readonly ConcurrentDictionary<string, List<ChatMessage>> History = new();

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/", () => Results.Ok(new
        {
            service = "ContatoBrasil.Api",
            branch = "02-handoff",
            agents = new[]
            {
                TriadorAgent.Name, BillingAgent.Name, TecnicoAgent.Name, FidelizacaoAgent.Name
            }
        }));

        app.MapPost("/chat/{conversationId}", async (
            string conversationId,
            [FromBody] ChatRequest req,
            [FromServices] Workflow workflow,
            ILoggerFactory loggerFactory,
            CancellationToken ct) =>
        {
            var logger = loggerFactory.CreateLogger("ChatEndpoints");

            var messages = History.GetOrAdd(conversationId, _ => []);
            messages.Add(new ChatMessage(ChatRole.User, req.Message));

            await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, messages, cancellationToken: ct);
            await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

            var reply = new StringBuilder();
            string? currentAgent = null;
            List<ChatMessage>? newMessages = null;

            await foreach (WorkflowEvent evt in run.WatchStreamAsync().WithCancellation(ct))
            {
                switch (evt)
                {
                    case AgentResponseUpdateEvent upd:
                        if (upd.ExecutorId != currentAgent)
                        {
                            currentAgent = upd.ExecutorId;
                            logger.LogInformation("agente-atual: {Agent}", currentAgent);
                        }
                        reply.Append(upd.Update.Text);
                        break;

                    case WorkflowOutputEvent done:
                        newMessages = done.As<List<ChatMessage>>();
                        break;
                }
            }

            if (newMessages is not null)
            {
                // AddRange só do que é novo (já sabemos o tamanho anterior).
                var toAppend = newMessages.Skip(messages.Count).ToList();
                messages.AddRange(toAppend);
            }

            return Results.Ok(new ChatReply(
                ConversationId: conversationId,
                Reply: reply.ToString().Trim(),
                Agent: currentAgent ?? TriadorAgent.Name));
        });

        return app;
    }
}

public sealed record ChatRequest(string Message);
public sealed record ChatReply(string ConversationId, string Reply, string Agent);
