# Contato Brasil 0800

Central de atendimento multi-agente de uma telco fictícia. É a base da palestra
**"Agentes sem fronteiras: Microsoft Agent Framework 1.0 na prática"**
(TDC Summit São Paulo 2026, Alexandre Costa / magoolation) e foi desenhada pra
mostrar, branch a branch, como empilhar as capacidades do Agent Framework 1.0
GA: tools, handoff multi-agente, human-in-the-loop e Model Context Protocol.

Stack:
- .NET 10 LTS (SDK 10.0.202) + C# 14
- Aspire 13.2 (AppHost + ServiceDefaults)
- Microsoft Agent Framework 1.3 (`Microsoft.Agents.AI*`, namespace `Microsoft.Agents.AI`)
- Microsoft.Extensions.AI 10.5 (abstração `IChatClient`) + OpenAI SDK 2.10
- ModelContextProtocol C# SDK 1.2 (server + cliente, transport streamable-http)
- Blazor Server (cliente WebChat e console Atendente) com SignalR
- PostgreSQL + Redis (via Aspire containers)
- GitHub Models em dev (trocável por Microsoft Foundry em prod pelo mesmo `IChatClient`)

## Arquitetura

```mermaid
flowchart LR
    subgraph User["👤 Cliente"]
        WebChat[WebChat Blazor]
    end
    subgraph Backend["🎯 ContatoBrasil.Api"]
        Tri[Triador]
        Bil[BillingAgent]
        Tec[TecnicoAgent]
        Fid[FidelizacaoAgent]
        Queue[(ApprovalQueue + SignalR Hub)]
    end
    subgraph Ops["🧑‍💼 Atendente"]
        Console[Console Blazor]
    end
    subgraph Mcp["🔌 ContatoBrasil.Mcp"]
        CrmTools["consultar_fatura · emitir_segunda_via · diagnosticar_conexao · agendar_tecnico"]
        OssTools["abrir_protocolo · consultar_protocolo"]
    end

    WebChat -->|POST /chat/id| Tri
    Tri -.handoff.-> Bil
    Tri -.handoff.-> Tec
    Tri -.handoff.-> Fid

    Bil -->|MCP tools| Mcp
    Tec -->|MCP tools| Mcp

    Fid -->|"AplicarDesconto / CancelarContrato (approval-required)"| Queue
    Queue <-->|SignalR| Console
    Console -->|POST /approvals/id/decide| Queue
```

## Branches

Cada branch roda sozinha e incrementa a anterior.

| Branch | O que adiciona | Demo |
|--------|-----------------|------|
| [`main`](../../tree/main) | Aspire + 7 projetos + Blazor + Postgres/Redis + CRM/OSS fake. Sem IA. | Tour pela arquitetura. |
| [`01-tools`](../../tree/01-tools) | `BillingAgent` via `new ChatClientAgent(IChatClient, ChatClientAgentOptions)` com `ConsultarFatura` + `EmitirSegundaVia` criadas por `AIFunctionFactory.Create`. | Tool-calling em pt-BR. |
| [`02-handoff`](../../tree/02-handoff) | Triador + BillingAgent + TecnicoAgent + FidelizacaoAgent num `AgentWorkflowBuilder.CreateHandoffBuilderWith(...)` rodando com `InProcessExecution.RunStreamingAsync` + loop de `WorkflowEvent`. | Um prompt, handoff entre agentes. |
| [`03-human-in-loop`](../../tree/03-human-in-loop) | `ApprovalRequiredAIFunction` em `AplicarDesconto` e `CancelarContrato`. `ApprovalQueue` + SignalR Hub. Console do atendente tem cards de aprovação em tempo real. | Cliente pede cancelamento → atendente aprova → cliente recebe protocolo. |
| [`04-mcp`](../../tree/04-mcp) | `ContatoBrasil.Mcp` vira server MCP com `AddMcpServer().WithHttpTransport()`. Api conecta via `McpClient.CreateAsync` + `HttpClientTransport(StreamableHttp)`. `McpClientTool` herda de `AIFunction`, então vai direto. | Mostra descoberta de tools em runtime e Aspire Dashboard com os dois processos. |

## Como rodar

Pré-requisitos: **.NET 10 SDK (≥ 10.0.202)**, **Docker rodando**, **Aspire CLI 13.2+**
(`dotnet tool install --global Aspire.Cli --prerelease` caso não tenha) e um
**Personal Access Token do GitHub** com acesso ao GitHub Models.

Setup:

```bash
# 1. Confie no certificado de dev HTTPS local
dotnet dev-certs https --trust

# 2. Guarde o PAT do GitHub como user-secret do AppHost
dotnet user-secrets --project src/ContatoBrasil.AppHost \
    set "Parameters:github-token" "$(gh auth token)"

# 3. Restaure e compile tudo
dotnet build ContatoBrasil.sln

# 4. Suba a stack
aspire start --apphost src/ContatoBrasil.AppHost/ContatoBrasil.AppHost.csproj
aspire wait webchat

# 5. Abra o dashboard (URL impressa pelo aspire start) e o WebChat
#    (aspire describe webchat  → copie http://localhost:528X)
```

Pra parar: `aspire stop`.

### Comandos de validação por branch

Todos usam o [Playwright](https://playwright.dev) (sub-projeto `scripts/`):

```bash
cd scripts && npm install && npx playwright install chromium && cd ..

# 01-tools
node scripts/e2e-webchat.mjs http://localhost:5280

# 02-handoff
node scripts/e2e-handoff.mjs http://localhost:5280

# 03-human-in-loop / 04-mcp (usa WebChat + Atendente)
node scripts/e2e-hitl.mjs http://localhost:5280 http://localhost:5380
```

### Variáveis de ambiente / user-secrets

| Nome | Default | Para quê |
|------|---------|----------|
| `Parameters:github-token` (secret) | — | PAT com escopo models. Definido via `dotnet user-secrets` no `AppHost`. |
| `Parameters:github-model` | `gpt-4o-mini` | Modelo do GitHub Models. |
| `Parameters:github-endpoint` | `https://models.inference.ai.azure.com` | Endpoint OpenAI-compatível. |
| `ContatoBrasil:ModelProvider` | `github` | Trocar por `foundry` quando adicionar o caminho Foundry. |

Para produção com Microsoft Foundry, trocar o `ChatClientFactory` para instanciar
o `IChatClient` via `AIProjectClient(...).GetProjectOpenAIClient().GetProjectResponsesClient().AsIChatClient(deployment)`.
O resto do código (agents, workflow, approvals, MCP) não muda.

## Estrutura do repo

```
contato-brasil/
├── README.md / DECISIONS.md / BRANCH.md
├── global.json                 (.NET SDK 10.0.202)
├── Directory.Build.props       (TFM + nullable + warnings-as-errors parcial)
├── Directory.Packages.props    (central package management)
├── ContatoBrasil.sln
├── scripts/                    Playwright e2e (opcional)
├── src/
│   ├── ContatoBrasil.AppHost/          Aspire 13.2 (entry point)
│   ├── ContatoBrasil.ServiceDefaults/  OTel + health checks + service discovery
│   ├── ContatoBrasil.Api/              Host dos agentes + endpoints + SignalR hub
│   ├── ContatoBrasil.Mcp/              MCP Server (só na 04-mcp)
│   ├── ContatoBrasil.WebChat/          Blazor do cliente
│   ├── ContatoBrasil.Atendente/        Blazor do atendente (console)
│   └── ContatoBrasil.Fakes/            InMemoryCrm + InMemoryOss
└── tests/
    └── ContatoBrasil.Api.Tests/        xUnit
```

## Licença

MIT.
