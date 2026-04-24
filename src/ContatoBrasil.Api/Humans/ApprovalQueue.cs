using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace ContatoBrasil.Api.Humans;

public interface IApprovalQueue
{
    /// <summary>
    /// Enfileira uma solicitação e bloqueia até o atendente decidir ou o timeout expirar.
    /// </summary>
    Task<ApprovalDecision> EnqueueAndAwaitAsync(ApprovalRequest request, TimeSpan timeout, CancellationToken ct);

    /// <summary>Resolve uma solicitação pendente com a decisão do atendente.</summary>
    bool TryResolve(ApprovalDecision decision);

    /// <summary>Todos os pendentes (pro console listar ao carregar).</summary>
    IReadOnlyCollection<ApprovalRequest> Pending();
}

/// <summary>
/// Implementação em memória: ideal para a demo. Em produção daria pra trocar
/// o dicionário por Redis (pub/sub + hash) sem mudar nenhum consumidor, pois a
/// interface é quem aparece no DI.
/// </summary>
public sealed class InMemoryApprovalQueue(IHubContext<ApprovalHub> hub, ILogger<InMemoryApprovalQueue> logger) : IApprovalQueue
{
    private readonly ConcurrentDictionary<string, PendingEntry> _pending = new();

    private sealed record PendingEntry(ApprovalRequest Request, TaskCompletionSource<ApprovalDecision> Tcs);

    public async Task<ApprovalDecision> EnqueueAndAwaitAsync(ApprovalRequest request, TimeSpan timeout, CancellationToken ct)
    {
        var tcs = new TaskCompletionSource<ApprovalDecision>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[request.RequestId] = new PendingEntry(request, tcs);

        logger.LogInformation("aprovacao pendente: {Id} ({Agent}.{Tool})", request.RequestId, request.Agent, request.ToolName);
        await hub.Clients.All.SendAsync("ApprovalEnqueued", request, ct);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);
        using var reg = cts.Token.Register(() => tcs.TrySetCanceled(cts.Token));

        try
        {
            return await tcs.Task.ConfigureAwait(false);
        }
        finally
        {
            _pending.TryRemove(request.RequestId, out _);
            await hub.Clients.All.SendAsync("ApprovalResolved", request.RequestId, ct);
        }
    }

    public bool TryResolve(ApprovalDecision decision)
    {
        if (!_pending.TryGetValue(decision.RequestId, out var entry))
        {
            return false;
        }
        return entry.Tcs.TrySetResult(decision);
    }

    public IReadOnlyCollection<ApprovalRequest> Pending() =>
        _pending.Values.Select(e => e.Request).ToList();
}

/// <summary>
/// Hub SignalR para o console do atendente. Cada solicitação vira um "ApprovalEnqueued"
/// e cada decisão um "ApprovalResolved".
/// </summary>
public sealed class ApprovalHub : Hub { }
