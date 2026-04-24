# 02-handoff — Triador + 3 especialistas

Delta sobre `01-tools`: o endpoint `POST /chat/{id}` passa a rodar um
**workflow de handoff** do Agent Framework (pacote `Microsoft.Agents.AI.Workflows`).
O **triador** recebe a pergunta do cliente e pode fazer hand-off para um de três
especialistas: **billing** (já existia), **tecnico** (diagnóstico + agendamento),
**fidelizacao** (simulação de retenção, desconto, cancelamento). Qualquer
especialista pode devolver para o triador.

**Arquivos novos:**
- `src/ContatoBrasil.Api/Agents/TriadorAgent.cs` + `TriadorPrompts.cs`
- `src/ContatoBrasil.Api/Agents/TecnicoAgent.cs` + `TecnicoPrompts.cs`
- `src/ContatoBrasil.Api/Agents/FidelizacaoAgent.cs` + `FidelizacaoPrompts.cs`
- `src/ContatoBrasil.Api/Tools/TecnicoTools.cs`
- `src/ContatoBrasil.Api/Tools/FidelizacaoTools.cs`
- `src/ContatoBrasil.Api/Workflows/AtendimentoWorkflow.cs`

**Alterados:**
- `src/ContatoBrasil.Api/ContatoBrasil.Api.csproj` — adiciona `Microsoft.Agents.AI.Workflows`
- `src/ContatoBrasil.Api/Program.cs` — registra triador + 3 especialistas + `Workflow`
- `src/ContatoBrasil.Api/Endpoints/ChatEndpoints.cs` — `InProcessExecution.RunStreamingAsync` + loop de `WorkflowEvent` (AgentResponseUpdateEvent / WorkflowOutputEvent)

**Tools usadas no handoff workflow** (injetadas automaticamente pelo builder):
- `handoff_to_billing`, `handoff_to_tecnico`, `handoff_to_fidelizacao`
- `handoff_to_triador` (para reversão)

**Como demonstrar:**
1. `aspire start --apphost src/ContatoBrasil.AppHost/ContatoBrasil.AppHost.csproj`
2. No WebChat, pergunte: _"Oi, quero cancelar meu plano"_ → Triador encaminha para Fidelização.
3. Em seguida: _"e a fatura deste mês está quanto?"_ → Fidelização devolve pro Triador que encaminha pro Billing.
