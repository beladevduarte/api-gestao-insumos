# Decisões

Registro das escolhas feitas na branch `evolucao`, na ordem em que as tarefas foram atacadas: 1, 9, 3, 8, 4, 5, 6, 2, 7, 11, 12, 10.

## 1. O projeto sobe do zero

- **API movida para `src/ZCK.OrdensProducao.Api`.** Com o `.csproj` na raiz, o SDK compila todo `.cs` abaixo dela, e o projeto de testes acabaria compilado dentro da API. A solution continua na raiz.
- **Connection string fora do código.** O `appsettings.json` não tem mais valor; ele vem de `appsettings.{Ambiente}.json` ou da variável `ConnectionStrings__DefaultConnection`. Fora de Development a API se recusa a subir sem ela, em vez de tentar um servidor que não existe.
- **Banco criado na subida.** A API chama `Database.Migrate()` ao iniciar (desligável por `Database:AplicarMigrationsAoIniciar`). Escolhi migrations em vez de `EnsureCreated` porque `EnsureCreated` não registra histórico e impediria as migrations seguintes.
- **Docker Compose.** SQL Server 2022 com healthcheck, API e front (build de produção servido por nginx). O banco fica na porta 14333 do host para não brigar com instalações locais do SQL Server na 1433. A API escuta na 5188 do host, a mesma do `dotnet run`, então a tela usa a mesma URL nos dois modos.
- **Front não abria.** O `main.ts` iniciava o app sem o `appConfig` e sem `provideHttpClient`, então o `InsumoService` não podia ser criado.
- **Observado e deixado para a tarefa 5:** com o Angular 21 sem zone.js, a lista chega da API (200) mas a tela fica em "Carregando..." até alguma interação.

## Tempo gasto

| Tarefa | Tempo |
|---|---|
| Exploração do projeto | a preencher |
| 1. Projeto sobe do zero | a preencher |

## Uso de IA

- Usei o Claude Code para explorar o repositório e o histórico do Git, e para escrever junto comigo os arquivos de Docker, a configuração por ambiente e este Manual. Revisei e testei cada mudança localmente antes do commit.
