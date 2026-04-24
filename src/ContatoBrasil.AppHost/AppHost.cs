// ContatoBrasil.AppHost — Orquestrador Aspire 13.2 da central de atendimento.
// Nesta branch (main) subimos apenas a infra + Blazor + Api (sem IA ainda).
// As branches 01-tools / 02-handoff / 03-human-in-loop / 04-mcp acendem
// progressivamente: tools -> handoff -> aprovação humana -> MCP.

var builder = DistributedApplication.CreateBuilder(args);

// -------- Infra: Postgres (histórico de conversas) + Redis (fila de aprovações) --------
var postgres = builder.AddPostgres("pg")
    .WithDataVolume(isReadOnly: false)
    .WithPgAdmin();

var conversas = postgres.AddDatabase("conversas");

var redis = builder.AddRedis("redis")
    .WithRedisInsight();

// -------- Parâmetros de modelo (secret) --------
// Em dev usamos GitHub Models (OpenAI-compatível); em prod trocamos por Foundry.
// Defina com:  dotnet user-secrets set "Parameters:github-token" "<PAT>"
var githubToken = builder.AddParameter("github-token", secret: true);
var githubModel = builder.AddParameter("github-model", value: "gpt-4o-mini");
var githubEndpoint = builder.AddParameter("github-endpoint", value: "https://models.inference.ai.azure.com");

// -------- MCP Server (CRM + OSS expostos via HTTP/SSE) --------
// Mantemos só o endpoint "http" default do projeto para evitar que o proxy
// da Aspire bloqueie o streamable-http do MCP.
var mcp = builder.AddProject<Projects.ContatoBrasil_Mcp>("mcp");

// -------- Api (host dos agentes) --------
var api = builder.AddProject<Projects.ContatoBrasil_Api>("api")
    .WithReference(conversas).WaitFor(conversas)
    .WithReference(redis).WaitFor(redis)
    .WithReference(mcp).WaitFor(mcp)
    .WithEnvironment("MCP_URL", mcp.GetEndpoint("http"))
    .WithEnvironment("GITHUB_TOKEN", githubToken)
    .WithEnvironment("GITHUB_MODEL", githubModel)
    .WithEnvironment("GITHUB_ENDPOINT", githubEndpoint);

// -------- Blazor do cliente --------
builder.AddProject<Projects.ContatoBrasil_WebChat>("webchat")
    .WithReference(api).WaitFor(api)
    .WithExternalHttpEndpoints();

// -------- Blazor do atendente (console de aprovações) --------
builder.AddProject<Projects.ContatoBrasil_Atendente>("atendente")
    .WithReference(api).WaitFor(api)
    // URL direta da api para o SignalR connection (service discovery não
    // funciona para WebSocket aqui).
    .WithEnvironment("API_URL", api.GetEndpoint("http"))
    .WithExternalHttpEndpoints();

await builder.Build().RunAsync();
