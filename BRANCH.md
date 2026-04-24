# main — baseline sem IA

Branch base da série. Entrega a estrutura completa para que todas as demais
branches foquem só no comportamento do Agent Framework.

**O que está aqui:**
- Solução com 7 projetos (+ 1 de testes) e _Directory.Packages.props_
- Aspire 13.2 orquestrando Postgres, Redis, Api, WebChat e Atendente
- CRM/OSS em memória (`ContatoBrasil.Fakes`) com 50 clientes seeded
- WebChat do cliente (Blazor Server) que bate em `POST /chat/{id}` — retorna echo
- Console do atendente (Blazor Server) com página vazia (se enche em `03-human-in-loop`)
- `ContatoBrasil.Mcp` presente como placeholder (passa a ser server MCP em `04-mcp`)
- Testes xUnit cobrindo os fakes

**O que NÃO está aqui ainda:**
- Nenhum agente. Nenhuma chamada ao GitHub Models / Foundry.
- Sem Triador, sem handoff, sem aprovações, sem MCP.

**Como rodar:**
```bash
dotnet user-secrets --project src/ContatoBrasil.AppHost set "Parameters:github-token" "<seu-PAT>"
dotnet run --project src/ContatoBrasil.AppHost
```
