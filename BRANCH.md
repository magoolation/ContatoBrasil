# 03-human-in-loop — Aprovação humana para ações sensíveis

Delta sobre `02-handoff`: **AplicarDesconto** e **CancelarContrato** agora são
envolvidas em `ApprovalRequiredAIFunction`. Quando o FidelizacaoAgent tenta
executá-las, o Agent Framework pausa o workflow e emite um
`RequestInfoEvent` cujo payload é `ToolApprovalRequestContent`. A Api
enfileira na `ApprovalQueue`, notifica o console do atendente via SignalR
e aguarda a decisão. O workflow só volta a andar após
`run.SendResponseAsync(info.Request.CreateResponse(tac.CreateResponse(approved: …)))`.

**Arquivos novos (Api):**
- `Humans/ApprovalModels.cs` — `ApprovalRequest`, `ApprovalDecision`
- `Humans/ApprovalQueue.cs` — `IApprovalQueue`, `InMemoryApprovalQueue`, `ApprovalHub` (SignalR)
- `Endpoints/ApprovalEndpoints.cs` — `GET /approvals`, `POST /approvals/{id}/decide`

**Arquivos novos (Atendente):**
- `Components/Pages/Aprovacoes.razor` — cards de pendentes em tempo real

**Alterados:**
- `Agents/FidelizacaoAgent.cs` — aplicar e cancelar agora envolvidos em `ApprovalRequiredAIFunction`
- `Agents/FidelizacaoPrompts.cs` — avisa cliente que pode haver pausa para aprovação
- `Endpoints/ChatEndpoints.cs` — case `RequestInfoEvent` + `TryGetDataAs<ToolApprovalRequestContent>` + loop de aprovação
- `Program.cs` — `AddSignalR`, registro da queue, `MapHub<ApprovalHub>`, CORS com credentials
- `ContatoBrasil.Atendente.csproj` — adiciona `Microsoft.AspNetCore.SignalR.Client`

**Fluxo de demo:**
1. Cliente: _"Quero cancelar, CPF 10000000000"_.
2. Triador → Fidelização, que simula retenção e (se o cliente insistir) tenta `CancelarContrato`.
3. Workflow para, aparece um card no console do Atendente.
4. Atendente aprova → workflow destrava → cliente recebe o protocolo de cancelamento.
5. Se atendente nega (ou timeout de 2 min), o agente recebe `approved: false` e propõe outro caminho.
