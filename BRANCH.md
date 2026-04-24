# 01-tools — BillingAgent com 2 tools

Delta sobre `main`: a Api passa a hospedar um `ChatClientAgent` de verdade,
o **BillingAgent**, construído via `chatClient.CreateAIAgent(instructions, name, description, tools)`
do pacote `Microsoft.Agents.AI.OpenAI`. Duas tools descobertas por reflection
(`AIFunctionFactory.Create`) dão acesso ao CRM fake: `ConsultarFatura` e `EmitirSegundaVia`.
O WebChat continua batendo no mesmo `POST /chat/{id}` — agora a resposta vem do LLM
com tool-calling real.

**Arquivos novos:**
- `src/ContatoBrasil.Api/Agents/BillingAgent.cs`
- `src/ContatoBrasil.Api/Agents/BillingPrompts.cs`
- `src/ContatoBrasil.Api/Tools/BillingTools.cs`
- `src/ContatoBrasil.Api/Infrastructure/ChatClientFactory.cs`

**Alterados:**
- `src/ContatoBrasil.Api/ContatoBrasil.Api.csproj` — `Microsoft.Agents.AI*`, `Microsoft.Extensions.AI*`, `OpenAI`
- `src/ContatoBrasil.Api/Program.cs` — DI de `IChatClient` + `BillingTools` + keyed `AIAgent`
- `src/ContatoBrasil.Api/Endpoints/ChatEndpoints.cs` — `AgentThread` por conversa, `billing.RunAsync`

**Comportamento esperado:**
- Prompt: _"quanto é minha fatura? meu CPF é 10000000000"_
- O agente chama `ConsultarFatura(cpf: "10000000000")`, o fake devolve valor/vencimento e o agente responde em português.

**Como rodar:**
```bash
dotnet user-secrets --project src/ContatoBrasil.AppHost set "Parameters:github-token" "<PAT-com-models>"
aspire start --apphost src/ContatoBrasil.AppHost/ContatoBrasil.AppHost.csproj
aspire wait webchat
# Abra o WebChat pela URL impressa por `aspire describe webchat`
```
