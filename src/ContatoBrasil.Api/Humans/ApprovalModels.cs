namespace ContatoBrasil.Api.Humans;

/// <summary>
/// Solicitação de aprovação enfileirada para o atendente. Um <see cref="RequestId"/>
/// vem do <c>RequestInfoEvent.Request.RequestId</c> e é o que o workflow do Agent Framework
/// espera receber de volta para destravar a execução.
/// </summary>
public sealed record ApprovalRequest(
    string RequestId,
    string ConversationId,
    string Agent,
    string ToolName,
    string ArgumentsJson,
    DateTimeOffset EnqueuedAt);

public sealed record ApprovalDecision(
    string RequestId,
    bool Approved,
    string? Comment);
