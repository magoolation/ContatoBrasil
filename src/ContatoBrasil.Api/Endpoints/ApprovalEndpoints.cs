using ContatoBrasil.Api.Humans;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace ContatoBrasil.Api.Endpoints;

public static class ApprovalEndpoints
{
    public static IEndpointRouteBuilder MapApprovalEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/approvals", ([FromServices] IApprovalQueue q) => Results.Ok(q.Pending()));

        app.MapPost("/approvals/{requestId}/decide", (
            string requestId,
            [FromBody] DecideBody body,
            [FromServices] IApprovalQueue q) =>
        {
            var decision = new ApprovalDecision(requestId, body.Approved, body.Comment);
            return q.TryResolve(decision)
                ? Results.Ok(new { resolved = true })
                : Results.NotFound(new { error = "nenhuma aprovação pendente com este id" });
        });

        return app;
    }

    public sealed record DecideBody(bool Approved, string? Comment);
}
