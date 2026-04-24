# 04-mcp — MCP Server standalone + Api como cliente

Delta sobre `03-human-in-loop`: as tools de **billing** e **técnico** deixam de ser classes
locais no `Api` e passam a viver num servidor MCP próprio
(`ContatoBrasil.Mcp`), exposto via HTTP/SSE. A Api conecta no MCP, lista as
tools em runtime e as injeta diretamente nos agentes — como
`McpClientTool` herda de `AIFunction`, não há adapter.

O gate de aprovação humana (branch 03) continua valendo: `AplicarDesconto`
e `CancelarContrato` permanecem locais no `Api`, pois `ApprovalRequiredAIFunction`
depende de execução no mesmo processo.

**Arquivos novos:**
- `src/ContatoBrasil.Mcp/ContatoBrasil.Mcp.csproj` — Web SDK + `ModelContextProtocol.AspNetCore`
- `src/ContatoBrasil.Mcp/Program.cs` — `AddMcpServer().WithHttpTransport().WithToolsFromAssembly()`
- `src/ContatoBrasil.Mcp/Tools/CrmMcpTools.cs` — `[McpServerToolType]` expondo as 4 tools de CRM
- `src/ContatoBrasil.Mcp/Tools/OssMcpTools.cs` — protocolos OSS
- `src/ContatoBrasil.Api/Infrastructure/McpToolsets.cs` — `McpClient.CreateAsync` + `HttpClientTransport` + `ListToolsAsync`

**Alterados:**
- `src/ContatoBrasil.Api/Agents/BillingAgent.cs` — consome `McpClientTool` filtrado por nome
- `src/ContatoBrasil.Api/Agents/TecnicoAgent.cs` — idem
- `src/ContatoBrasil.Api/Program.cs` — remove `InMemoryOss` e `BillingTools`/`TecnicoTools` do DI; adiciona `McpToolsets`
- `src/ContatoBrasil.AppHost/AppHost.cs` — `AddProject<Projects.ContatoBrasil_Mcp>("mcp")` com `HttpEndpoint`, Api recebe `MCP_URL`

**Como validar:**
```bash
aspire start --apphost src/ContatoBrasil.AppHost/ContatoBrasil.AppHost.csproj
aspire logs mcp        # deve mostrar "ConsultarFatura, EmitirSegundaVia, ..."
aspire logs api        # "4 tools MCP descobertas: ConsultarFatura, ..."
node scripts/e2e-webchat.mjs   # mesma pergunta de billing, agora via MCP
```

**O que permanece do 03-human-in-loop:**
- `FidelizacaoTools` / `FidelizacaoAgent` / `ApprovalRequiredAIFunction`
- `ApprovalQueue`, SignalR hub, console do Atendente
