# Decisões

Ordem de trabalho: 1, 9, 3, 8, 4, 5, 6, 2, 7, 11, 12, 10, com os testes escritos junto de cada tarefa. Execução no `Manual.md`; segurança no `PENTEST.md`.

## Escolhas por tarefa

**1. Sobe do zero.** A API foi para `src/` (com o `.csproj` na raiz, o SDK compilaria os testes dentro dela). A connection string saiu do código e é obrigatória fora de Development. As migrations rodam na subida com `Migrate()` (o `EnsureCreated` não guarda histórico). O Docker Compose sobe SQL Server, API e front. O front não abria porque o `main.ts` não carregava o `appConfig`.

**9. Repositório.** Projeto renomeado para `OrdensProducao.Api`, sem o `.db` que estava solto na raiz e sem nenhuma senha de produção. A URL da API fica em `environments`.

**3. Regras.** A validação de formato (`InsumoValidador`) fica separada da regra de nome único (`InsumoService`, que usa `IInsumoRepository` e não o `DbContext`). Espaços extras são normalizados, a unidade aceita qualquer caixa e o custo vai até 999.999.999,99, para não estourar a coluna. O `InsumoRequest` não tem `Id`. Os erros saem em ProblemDetails, em português.

**4, 5 e 6. Tela e busca.** Sem zone.js, a tela antiga não redesenhava quando a API respondia; o estado foi para signals com `OnPush`. A recarga usa `switchMap` (uma resposta atrasada não sobrescreve a nova), a busca espera 350 ms de pausa na digitação, e a paginação é no servidor. Cada erro da API aparece no campo certo.

**2. Migrations.** A migration original `20260306105255_Inicial` tinha sido reescrita como `InitialCreate`, o que quebraria bancos já existentes. Restaurei a original (o SQL é idêntico, só o namespace mudou) e criei `AdicionaInsumos`: tabela `Insumos` com índice único no nome (nomes repetidos ao mesmo tempo dão 409, não 500) e `Quantidade` com 4 casas, como já declarava o modelo. Num SQL Server real, um banco com a `Inicial` e dados recebeu só a nova migration sem perder nada, e um banco vazio foi criado do zero. Bancos da `InitialCreate` antiga se ajustam com `scripts/ajustar-banco-initialcreate.sql`.

**7. Testes.** 168 no backend (unitários das regras e integração com `WebApplicationFactory` + SQLite em memória, 6 deles contra um SQL Server real) e 49 no front. O repositório é um fake, não um mock, porque as regras dependem de estado. A cobertura da camada de regras tem limite de 80%, que reprova o build, e hoje está em 100%. Depois da entrega, uma conferência num SQL Server real achou dois erros 500 que o SQLite não acusa, corrigidos com teste: página gigante na listagem (o cálculo estourava o `int`) e quantidade acima da coluna numa ordem (agora 400, com máximo de 999.999.999,9999).

**11. Segurança.** Rodei o pentest antes de corrigir: 13 de 23 testes reprovados (3 deles, T05, T06 e T22, por ainda não existir login); depois, 0. JWT só nas escritas, com um usuário da configuração e a senha em hash. Limite por IP (5 logins e 30 escritas por minuto), corpo de até 64 KB, CORS só para o front, cabeçalhos e CSP, e erro 500 genérico. Atualizações de patch zeraram as dependências vulneráveis da API e do navegador.

**12. CI.** Três jobs: API (build, testes, cobertura e pacotes), front (audit, testes e build) e Docker, que sobe o compose do zero e testa login, cadastro e CSP.

## Depois da entrega: migração para o .NET 10

O .NET 8 saiu de suporte em 10/11/2026 e deixou de receber correção de segurança. Fui para o 10, e não para o 11, porque ele é a versão de suporte longo. O que a troca exigiu:

- **Banco:** nenhuma migration nova. Desde o EF Core 9, `Migrate()` falha se o modelo tiver mudança sem migration, e a API não subiria; um teste confere isso antes do deploy.
- **Proxy confiável:** `KnownNetworks` ficou obsoleto e virou `KnownIPNetworks`.
- **Swagger:** o Swashbuckle 10 mudou a forma de declarar o token. Um teste confere o documento gerado.
- **Testes:** o EF Core soma as configurações de cada `AddDbContext`, e a troca de SQL Server por SQLite precisou remover também a configuração anterior.

## Bugs nas ordens de produção

Para cada bug, escrevi primeiro um teste que **falhava no código original**.

| # | O que acontecia | Como encontrei | Correção |
|---|---|---|---|
| 1 | `SaveChangesAsync()` sem `await`: respondia antes de gravar, com `id = 0` | Aviso CS4014 no build | `await` |
| 2 | Cancelar um id inexistente dava `NullReferenceException` (500) | Leitura: `FirstOrDefault` usado sem checar nulo | 404 |
| 3 | O POST recebia a entidade, e o cliente escolhia `Id` e `Status` | Leitura: `[FromBody] OrdemProducao` | DTO; status sempre "Pendente" |
| 4 | N+1: 6 consultas para listar 5 ordens | Consulta por ordem no `foreach`; contei com um interceptor do EF | `Include(o => o.Itens)` |
| 5 | A mesma ordem podia ser cancelada várias vezes | Leitura: nenhum teste do status atual | 409, também em pedidos simultâneos |
| 6 | Descrição vazia e quantidade negativa eram aceitas | POST de teste com dados inválidos | Validação com erros por campo |

## O que ficou de fora

- **Tela de ordens de produção:** o front cobre só os insumos.
- **Ligação entre item da receita e insumo:** o item guarda o nome como texto, sem chave estrangeira; um insumo em uso pode ser excluído.
- **Usuários e perfis:** um único usuário, sem revogação nem renovação de token.
- **Produção:** HTTPS no proxy e limite distribuído (veja o `PENTEST.md`).
- **Testes de ponta a ponta no navegador:** o fluxo foi conferido à mão e pelo teste de fumaça do CI.

## Tempo gasto

2 dias para as 12 tarefas, incluindo a exploração do projeto e a documentação.

## Uso de IA

Usei o Claude Code como assistente de programação: na exploração do repositório, na escrita de código, testes, script de pentest, CI e documentação, e para rodar verificações. A ordem das tarefas, o escopo e as decisões de produto foram meus, e revisei cada mudança antes do commit.
