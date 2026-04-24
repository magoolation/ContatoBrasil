using ContatoBrasil.Fakes;

// MCP Server standalone da Contato Brasil.
// Expõe tools do CRM e do OSS via HTTP/SSE para serem descobertas pela Api
// em runtime. A Api deixa de depender do assembly Fakes na branch 04-mcp.

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Fakes que o Api usava ganham vida aqui.
builder.Services.AddSingleton<InMemoryCrm>();
builder.Services.AddSingleton<InMemoryOss>();

builder.Services
    .AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)
    .WithToolsFromAssembly();

var app = builder.Build();

app.MapDefaultEndpoints();
app.MapMcp();

await app.RunAsync();
