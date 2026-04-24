# Decisões técnicas / desvios do prompt

Consolidação de tudo que mudei em relação ao brief inicial da palestra —
em geral porque a API real do Microsoft Agent Framework 1.x diverge do
que estava escrito no prompt, ou porque rodando ponta-a-ponta apareceu um
motivo concreto pra reformular.

## Agent Framework — nomes reais confirmados em runtime

| No prompt | Na API real (1.3, validada via Context7 e build) |
|-----------|--------------------------------------------------|
| `chatClient.AsAIAgent(instructions, tools)` sobre `IChatClient` | **Usei `new ChatClientAgent(IChatClient, ChatClientAgentOptions { ChatOptions = new ChatOptions { Instructions, Tools } })`** — é o caminho que a doc oficial (`/agents/` e `/workflows/orchestrations/handoff`) apresenta como padrão. `Instructions` vive em `ChatOptions`, não em `ChatClientAgentOptions`. |
| `AgentRunUpdateEvent` | **`AgentResponseUpdateEvent`** (com `ExecutorId` e `Update.Text`). |
| `InProcessExecution.StreamAsync(workflow, input)` devolvendo `Run` | **`InProcessExecution.RunStreamingAsync(workflow, messages)` devolve `StreamingRun`**. Precisa `await run.TrySendMessageAsync(new TurnToken(emitEvents: true))` pra começar. |
| `run.WatchStreamAsync()` | ✅ mantido. |
| `WorkflowOutputEvent.As<T>()` | ✅ existe (com assinatura genérica). |
| `ApprovalRequestedEvent` / `ProvideApprovalAsync` | **Não existem mais**. O fluxo de aprovação passa por `RequestInfoEvent` com `TryGetDataAs<ToolApprovalRequestContent>(out …)`, e o destravamento é `run.SendResponseAsync(info.Request.CreateResponse(tac.CreateResponse(approved: bool)))`. |
| `ToolApprovalRequestContent.FunctionCall` | **`ToolApprovalRequestContent.ToolCall`** — tipado como `ToolCallContent` (base), que em runtime é `FunctionCallContent`. É preciso fazer `(FunctionCallContent)tac.ToolCall` para ler `Name` e `Arguments`. |
| `AgentThread` / `agent.GetNewThread()` | **`AgentSession` via `agent.CreateSessionAsync()`** no ramo `ChatClientAgent`. |
| `AgentWorkflowBuilder.CreateHandoffBuilderWith(triador).WithHandoff(a).WithHandoff(b)` | A API real é `WithHandoffs(source, [targets])` (plural, com listas). Usei `WithHandoffs(triador, [billing, tecnico, fidelizacao])` + `WithHandoffs([especialistas], triador)` para permitir retorno. |
| (não citado) | O `AgentWorkflowBuilder` ainda está marcado como **evaluation-only** no 1.3 — diagnóstico `MAAIW001`. Adicionei `<NoWarn>$(NoWarn);MAAIW001</NoWarn>` na `ContatoBrasil.Api.csproj` para não tratar como erro. |

## ModelContextProtocol — nomes reais

| No prompt | Na API real (1.2) |
|-----------|-------------------|
| `McpClientFactory.CreateAsync(transport)` | **`McpClient.CreateAsync(transport)`** — o factory antigo foi removido. |
| `StdioClientTransport` | ✅ existe, mas usei **`HttpClientTransport` com `HttpTransportMode.StreamableHttp`** em vez de stdio. Motivo: Aspire orquestra processos como serviços HTTP — stdio deixaria o MCP Server "fora" do grafo Aspire (sem health check, sem telemetria conjunta). O trade-off é um processo a mais escutando HTTP, aceitável para uma demo. |
| Nomes PascalCase das tools (ex. `ConsultarFatura`) | O server expõe em **snake_case** (`consultar_fatura`). O SDK faz o mapping; é isso que aparece no `McpClientTool.Name`. Os filtros no `BillingAgent`/`TecnicoAgent` usam snake_case. |

## Aspire / infraestrutura

- **Parâmetro `github-token`** não tem default. Com `Value missing`, o Aspire congela os downstream — por isso o README instrui `dotnet user-secrets set "Parameters:github-token" "..."` como passo obrigatório.
- **API_URL para SignalR do Atendente**: service discovery (`https+http://api`) não resolve fora de `HttpClient`. Exponho `api.GetEndpoint("http")` como env var `API_URL` e o hub conecta direto.
- **MCP endpoint**: tentei primeiro expor `WithHttpEndpoint(name: "mcp-http", env: "PORT")`. Isso criou um proxy da Aspire que engasgava no streamable-http do MCP (`GET /` → timeout de 30s). Voltei ao endpoint default (`mcp.GetEndpoint("http")` sobre a URL do `launchSettings.json`) — funciona porque o cliente sabe fazer `POST /`.
- `FidelizacaoTools` **continua local** no `Api`, mesmo na branch `04-mcp`. Isso é intencional: `ApprovalRequiredAIFunction` só faz sentido quando a tool executa no mesmo processo que trata o `RequestInfoEvent`. Se mover pra MCP, perderíamos o gate de aprovação.

## Pacotes: versões que evitam conflito

Três alinhamentos que deram trabalho:

| Pacote | Versão escolhida | Por quê |
|--------|-------------------|---------|
| `OpenAI` | `2.10.0` | `Microsoft.Agents.AI.OpenAI 1.3.0` referencia `OpenAI >= 2.10`. Versões menores batem com `error CS1705: Assembly ... uses OpenAI 2.10 which has a higher version than referenced`. |
| `Microsoft.Extensions.AI` / `.AI.OpenAI` | `10.5.0` | Versões 9.9.x buscam tipos antigos do `OpenAI` (ex: `OpenAIResponseClient`) que saíram na 2.10 com nome/forma diferentes. A linha 10.x está casada com `OpenAI 2.10`. |
| `Microsoft.Extensions.Hosting` / `ServiceDiscovery` | `10.0.5` / `10.1.0` | Aspire 13.2 exige ≥ 10.0.5. Valores menores pedidos centralizadamente disparam `NU1109 Detected package downgrade`. |

## Console do atendente e hub SignalR

O prompt sugeriu `ApprovalQueue` em Redis. Como a queue só precisa de:
- um `TaskCompletionSource<ApprovalDecision>` por requisição
- um hub SignalR para notificar o navegador

implementei `InMemoryApprovalQueue : IApprovalQueue`. A interface mantém o
contrato aberto: trocar por Redis (ou Postgres) é adicionar uma nova classe
e re-registrar no DI. Pra demo local do TDC o in-memory bastou.

## Validação end-to-end

Cada branch foi validada via Playwright headless (scripts em `scripts/`):

- **01-tools**: `e2e-webchat.mjs` — cliente pergunta fatura, agente chama `ConsultarFatura`, responde valor R$ 99,90.
- **02-handoff**: `e2e-handoff.mjs` — cliente pede cancelamento, triador encaminha, Fidelização chama `SimularRetencao` e apresenta 3 ofertas (RET20, UP-FIBRA, RET30-12).
- **03-human-in-loop**: `e2e-hitl.mjs` — abre WebChat e Atendente em paralelo, cliente força cancelamento, card aparece no console com `tool=CancelarContrato`, atendente aprova, cliente recebe protocolo `CANC-XXXXXXX`.
- **04-mcp**: `e2e-webchat.mjs` + `e2e-hitl.mjs` — mesmas respostas, mas as tools de billing/técnico agora vêm via `McpClient` do processo `mcp`.

## Não entregues (em relação ao prompt)

- **Redação de PII** via `ContatoBrasil:RedactPII = true` — propriedade existe em `appsettings.json` mas ainda não tem implementação. Entra como middleware no `ChatClientAgent` (provavelmente via `chatClient.AsBuilder().Use(...).Build()`).
- **Métricas custom `contato_brasil.workflow`** (`handoffs_total{...}`, `approvals_total{...}`, etc.). O `Meter` está criado em `ServiceDefaults`, mas ainda não emitimos os contadores.
- **Testes do prompt**:
  - `BillingAgent_chama_consultarFatura_quando_pergunta_valor` (FakeChatClient) — não entregou porque exigia escrever um `TestChatClient` que simule tool-calling. Cobrimos os DTOs das tools via `BillingTools_Tests` (branch 01-tools).
  - `Aprovacao_bloqueia_execucao_ate_decisao` — cobertura terminou sendo ponta-a-ponta via Playwright, não unitária.

Nenhum desses bloqueia uma apresentação — ficam como "próximos passos" no deck do TDC.
