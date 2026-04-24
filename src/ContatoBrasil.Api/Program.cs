using ContatoBrasil.Api.Endpoints;
using ContatoBrasil.Fakes;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Conexões de infra gerenciadas pelo Aspire.
builder.AddNpgsqlDataSource("conversas");
builder.AddRedisClient("redis");

// CRM/OSS em memória — na branch 04-mcp passam a vir do MCP Server.
builder.Services.AddSingleton<InMemoryCrm>();
builder.Services.AddSingleton<InMemoryOss>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(p => p
        .AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

app.MapDefaultEndpoints();
app.UseCors();

// Endpoint base (main): ainda não há IA. Apenas echo para validar a esteira.
app.MapChatEndpoints();

await app.RunAsync();
