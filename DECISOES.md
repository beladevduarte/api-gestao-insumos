# Decisões

Ordem de trabalho: 1, 9, 3, 8, 4, 5, 6, 2, 7, 11, 12, 10, com os testes escritos junto de cada tarefa. Execução no `Manual.md`; segurança no `PENTEST.md`.

## Escolhas por tarefa

**1. Sobe do zero.** A API foi para `src/` (com o `.csproj` na raiz, o SDK compilaria os testes dentro dela). A connection string saiu do código e é obrigatória fora de Development. As migrations rodam na subida com `Migrate()` (o `EnsureCreated` não guarda histórico). O Docker Compose sobe SQL Server, API e front. O front não abria porque o `main.ts` não carregava o `appConfig`.

**9. Repositório.** Projeto renomeado para `OrdensProducao.Api`, sem o `.db` que estava solto na raiz e sem nenhuma senha de produção. A URL da API fica em `environments`.

**3. Regras.** A validação de formato (`InsumoValidador`) fica separada da regra de nome único (`InsumoService`, que usa `IInsumoRepository` e não o `DbContext`). Espaços extras são normalizados, a unidade aceita qualquer caixa e o custo vai até 999.999.999,99, para não estourar a coluna. O `InsumoRequest` não tem `Id`. Os erros saem em ProblemDetails, em português.

**4, 5 e 6. Tela e busca.** Sem zone.js, a tela antiga não redesenhava quando a API respondia; o estado foi para signals com `OnPush`. A recarga usa `switchMap` (uma resposta atrasada não sobrescreve a nova), a busca espera 350 ms de pausa na digitação, e a paginação é no servidor. Cada erro da API aparece no campo certo.

**2. Migrations.** A migration original `20260306105255_Inicial` tinha sido reescrita como `InitialCreate`, o que quebraria bancos já existentes. Restaurei a original (o SQL é idêntico, só o namespace mudou) e criei `AdicionaInsumos`: tabela `Insumos` com índice único no nome (nomes repetidos ao mesmo tempo dão 409, não 500) e `Quantidade` com 4 casas, como já declarava o modelo. Num SQL Server real, um banco com a `Inicial` e dados recebeu só a nova migration sem perder nada, e um banco vazio foi criado do zero. Bancos da `InitialCreate` antiga se ajustam com `scripts/ajustar-banco-initialcreate.sql`.

**7. Testes.** 123 no backend (unitários das regras e integração com `WebApplicationFactory` + SQLite em memória) e 47 no front. O repositório é um fake, não um mock, porque as regras dependem de estado. A cobertura da camada de regras tem limite de 80%, que reprova o build, e hoje está em 100%.

**11. Segurança.** Rodei o pentest antes de corrigir: 13 vulnerabilidades em 23 ataques; depois, 0. JWT só nas escritas, com um usuário da configuração e a senha em hash. Limite por IP (5 logins e 30 escritas por minuto), corpo de até 64 KB, CORS só para o front, cabeçalhos e CSP, e erro 500 genérico. Atualizações de patch zeraram as dependências vulneráveis da API e do navegador.

**12. CI.** Três jobs: API (build, testes, cobertura e pacotes), front (audit, testes e build) e Docker, que sobe o compose do zero e testa login, cadastro e CSP.

## Bugs nas ordens de produção

Para cada bug, escrevi primeiro um teste que **falhava no código original**.

| # | O que acontecia | Correção |
|---|---|---|
| 1 | `SaveChangesAsync()` sem `await`: respondia antes de gravar, com `id = 0` | `await` |
| 2 | Cancelar um id inexistente dava `NullReferenceException` (500) | 404 |
| 3 | O POST recebia a entidade, e o cliente escolhia `Id` e `Status` | DTO; status sempre "Pendente" |
| 4 | N+1: 6 consultas para listar 5 ordens | `Include(o => o.Itens)` |
| 5 | A mesma ordem podia ser cancelada várias vezes | 409 |
| 6 | Descrição vazia e quantidade negativa eram aceitas | Validação com erros por campo |

## O que ficou de fora

- **Tela de ordens de produção:** o front cobre só os insumos.
- **Ligação entre item da receita e insumo:** o item guarda o nome como texto, sem chave estrangeira; um insumo em uso pode ser excluído.
- **Usuários e perfis:** um único usuário, sem revogação nem renovação de token.
- **Produção:** HTTPS no proxy, `ForwardedHeaders` e limite distribuído (veja o `PENTEST.md`).
- **Testes de ponta a ponta no navegador:** o fluxo foi conferido à mão e pelo teste de fumaça do CI.

## Tempo gasto

| Tarefa | Tempo |
|---|---|
| Exploração do projeto | a preencher |
| 1 e 9. Sobe do zero e repositório | a preencher |
| 3 e 8. Regras e bugs das ordens | a preencher |
| 4, 5 e 6. Tela, busca e paginação | a preencher |
| 2. Migrations | a preencher |
| 7. Testes | a preencher |
| 11. Segurança e pentest | a preencher |
| 12 e 10. CI, PR e documentação | a preencher |

## Uso de IA

Usei o Claude Code (Anthropic) em todas as tarefas: exploração do repositório, código, testes, pentest, CI, documentação e verificações. A ordem, o escopo e as decisões de produto foram meus. Revisei cada mudança antes do commit.
