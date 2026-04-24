using ContatoBrasil.Api.Agents;
using ContatoBrasil.Api.Endpoints;
using ContatoBrasil.Api.Infrastructure;
using ContatoBrasil.Api.Tools;
using ContatoBrasil.Api.Workflows;
using ContatoBrasil.Fakes;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Infra orquestrada pelo Aspire.
builder.AddNpgsqlDataSource("conversas");
builder.AddRedisClient("redis");

// CRM/OSS em memória — viram tools externas do MCP Server na branch 04.
builder.Services.AddSingleton<InMemoryCrm>();
builder.Services.AddSingleton<InMemoryOss>();

// IChatClient central (GitHub Models em dev).
builder.Services.AddSingleton<IChatClient>(sp =>
    ChatClientFactory.CreateFromConfig(sp.GetRequiredService<IConfiguration>()));

// Tools de cada domínio.
builder.Services.AddSingleton<BillingTools>();
builder.Services.AddSingleton<TecnicoTools>();
builder.Services.AddSingleton<FidelizacaoTools>();

// Agentes (keyed por nome — o triador precisa resolver os especialistas).
builder.Services.AddKeyedSingleton<AIAgent>(TriadorAgent.Name, (sp, _) =>
    TriadorAgent.Create(sp.GetRequiredService<IChatClient>()));
builder.Services.AddKeyedSingleton<AIAgent>(BillingAgent.Name, (sp, _) =>
    BillingAgent.Create(sp.GetRequiredService<IChatClient>(), sp.GetRequiredService<BillingTools>()));
builder.Services.AddKeyedSingleton<AIAgent>(TecnicoAgent.Name, (sp, _) =>
    TecnicoAgent.Create(sp.GetRequiredService<IChatClient>(), sp.GetRequiredService<TecnicoTools>()));
builder.Services.AddKeyedSingleton<AIAgent>(FidelizacaoAgent.Name, (sp, _) =>
    FidelizacaoAgent.Create(sp.GetRequiredService<IChatClient>(), sp.GetRequiredService<FidelizacaoTools>()));

// Workflow de handoff.
builder.Services.AddSingleton<Workflow>(sp => AtendimentoWorkflow.Build(
    triador:     sp.GetRequiredKeyedService<AIAgent>(TriadorAgent.Name),
    billing:     sp.GetRequiredKeyedService<AIAgent>(BillingAgent.Name),
    tecnico:     sp.GetRequiredKeyedService<AIAgent>(TecnicoAgent.Name),
    fidelizacao: sp.GetRequiredKeyedService<AIAgent>(FidelizacaoAgent.Name)));

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.MapDefaultEndpoints();
app.UseCors();
app.MapChatEndpoints();

await app.RunAsync();
