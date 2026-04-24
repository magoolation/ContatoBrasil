using ContatoBrasil.Api.Agents;
using ContatoBrasil.Api.Endpoints;
using ContatoBrasil.Api.Infrastructure;
using ContatoBrasil.Api.Tools;
using ContatoBrasil.Fakes;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Infra orquestrada pelo Aspire.
builder.AddNpgsqlDataSource("conversas");
builder.AddRedisClient("redis");

// CRM/OSS em memória — na 04-mcp viram tools externas do MCP Server.
builder.Services.AddSingleton<InMemoryCrm>();
builder.Services.AddSingleton<InMemoryOss>();

// IChatClient é a abstração central (Microsoft.Extensions.AI). Em dev
// aponta pra GitHub Models; trocar o provider não afeta os agentes.
builder.Services.AddSingleton<IChatClient>(sp =>
    ChatClientFactory.CreateFromConfig(sp.GetRequiredService<IConfiguration>()));

// Tools + agente de faturamento (keyed por nome).
builder.Services.AddSingleton<BillingTools>();
builder.Services.AddKeyedSingleton<AIAgent>(BillingAgent.Name, (sp, _) =>
    BillingAgent.Create(
        sp.GetRequiredService<IChatClient>(),
        sp.GetRequiredService<BillingTools>()));

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.MapDefaultEndpoints();
app.UseCors();
app.MapChatEndpoints();

await app.RunAsync();
