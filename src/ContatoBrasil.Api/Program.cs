using ContatoBrasil.Api.Agents;
using ContatoBrasil.Api.Endpoints;
using ContatoBrasil.Api.Humans;
using ContatoBrasil.Api.Infrastructure;
using ContatoBrasil.Api.Tools;
using ContatoBrasil.Api.Workflows;
using ContatoBrasil.Fakes;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddNpgsqlDataSource("conversas");
builder.AddRedisClient("redis");

// O CRM continua local apenas para o FidelizacaoTools (que fica local por
// causa do gate de aprovação humana). Billing/Técnico agora vêm do MCP Server.
builder.Services.AddSingleton<InMemoryCrm>();
builder.Services.AddSingleton<FidelizacaoTools>();

// IChatClient central (GitHub Models em dev).
builder.Services.AddSingleton<IChatClient>(sp =>
    ChatClientFactory.CreateFromConfig(sp.GetRequiredService<IConfiguration>()));

// Cliente MCP compartilhado. Conecta uma vez na subida e reusa.
builder.Services.AddSingleton<McpToolsets>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("Mcp");
    return McpToolsets.CreateAsync(cfg, log).GetAwaiter().GetResult();
});

// Agentes.
builder.Services.AddKeyedSingleton<AIAgent>(TriadorAgent.Name, (sp, _) =>
    TriadorAgent.Create(sp.GetRequiredService<IChatClient>()));
builder.Services.AddKeyedSingleton<AIAgent>(BillingAgent.Name, (sp, _) =>
    BillingAgent.Create(sp.GetRequiredService<IChatClient>(), sp.GetRequiredService<McpToolsets>().AllTools));
builder.Services.AddKeyedSingleton<AIAgent>(TecnicoAgent.Name, (sp, _) =>
    TecnicoAgent.Create(sp.GetRequiredService<IChatClient>(), sp.GetRequiredService<McpToolsets>().AllTools));
builder.Services.AddKeyedSingleton<AIAgent>(FidelizacaoAgent.Name, (sp, _) =>
    FidelizacaoAgent.Create(sp.GetRequiredService<IChatClient>(), sp.GetRequiredService<FidelizacaoTools>()));

builder.Services.AddSingleton<Workflow>(sp => AtendimentoWorkflow.Build(
    triador:     sp.GetRequiredKeyedService<AIAgent>(TriadorAgent.Name),
    billing:     sp.GetRequiredKeyedService<AIAgent>(BillingAgent.Name),
    tecnico:     sp.GetRequiredKeyedService<AIAgent>(TecnicoAgent.Name),
    fidelizacao: sp.GetRequiredKeyedService<AIAgent>(FidelizacaoAgent.Name)));

// Fila de aprovações + hub SignalR.
builder.Services.AddSingleton<IApprovalQueue, InMemoryApprovalQueue>();
builder.Services.AddSignalR();

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .SetIsOriginAllowed(_ => true)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

var app = builder.Build();

app.MapDefaultEndpoints();
app.UseCors();
app.MapChatEndpoints();
app.MapApprovalEndpoints();
app.MapHub<ApprovalHub>("/hub/approvals");

await app.RunAsync();
