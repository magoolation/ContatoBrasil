using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using ContatoBrasil.Api.Agents;
using ContatoBrasil.Api.Humans;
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
    private static readonly ConcurrentDictionary<string, List<ChatMessage>> History = new();
    private static readonly TimeSpan ApprovalTimeout = TimeSpan.FromMinutes(2);

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/", () => Results.Ok(new
        {
            service = "ContatoBrasil.Api",
            branch = "03-human-in-loop",
            agents = new[]
            {
                TriadorAgent.Name, BillingAgent.Name, TecnicoAgent.Name, FidelizacaoAgent.Name
            }
        }));

        app.MapPost("/chat/{conversationId}", async (
            string conversationId,
            [FromBody] ChatRequest req,
            [FromServices] Workflow workflow,
            [FromServices] IApprovalQueue approvals,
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
            List<ChatMessage>? finalMessages = null;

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

                    case RequestInfoEvent info
                        when info.Request.TryGetDataAs(out ToolApprovalRequestContent? tac) && tac is not null:
                        {
                            // ToolCall é ToolCallContent (base). Em runtime é FunctionCallContent.
                            var functionCall = (FunctionCallContent)tac.ToolCall;
                            var pending = new ApprovalRequest(
                                RequestId: info.Request.RequestId,
                                ConversationId: conversationId,
                                Agent: currentAgent ?? FidelizacaoAgent.Name,
                                ToolName: functionCall.Name,
                                ArgumentsJson: JsonSerializer.Serialize(functionCall.Arguments),
                                EnqueuedAt: DateTimeOffset.UtcNow);

                            logger.LogInformation("aguardando aprovacao humana para {Tool} ({Id})", pending.ToolName, pending.RequestId);

                            ApprovalDecision decision;
                            try
                            {
                                decision = await approvals.EnqueueAndAwaitAsync(pending, ApprovalTimeout, ct);
                            }
                            catch (OperationCanceledException)
                            {
                                logger.LogWarning("timeout de aprovacao: {Id}", pending.RequestId);
                                decision = new ApprovalDecision(pending.RequestId, Approved: false, Comment: "timeout");
                            }

                            await run.SendResponseAsync(
                                info.Request.CreateResponse(tac.CreateResponse(approved: decision.Approved)));
                            break;
                        }

                    case WorkflowOutputEvent done:
                        finalMessages = done.As<List<ChatMessage>>();
                        break;
                }
            }

            if (finalMessages is not null)
            {
                var toAppend = finalMessages.Skip(messages.Count).ToList();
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
