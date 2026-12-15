# Decisões

Registro das escolhas feitas na branch `evolucao`, na ordem em que as tarefas foram atacadas: 1, 9, 3, 8, 4, 5, 6, 2, 7, 11, 12, 10.

## 1. O projeto sobe do zero

- **API movida para `src/OrdensProducao.Api`.** Com o `.csproj` na raiz, o SDK compila todo `.cs` abaixo dela, e o projeto de testes acabaria compilado dentro da API. A solution continua na raiz.
- **Connection string fora do código.** O `appsettings.json` não tem mais valor; ele vem de `appsettings.{Ambiente}.json` ou da variável `ConnectionStrings__DefaultConnection`. Fora de Development a API se recusa a subir sem ela, em vez de tentar um servidor que não existe.
- **Banco criado na subida.** A API chama `Database.Migrate()` ao iniciar (desligável por `Database:AplicarMigrationsAoIniciar`). Escolhi migrations em vez de `EnsureCreated` porque `EnsureCreated` não registra histórico e impediria as migrations seguintes.
- **Docker Compose.** SQL Server 2022 com healthcheck, API e front (build de produção servido por nginx). O banco fica na porta 14333 do host para não brigar com instalações locais do SQL Server na 1433. A API escuta na 5188 do host, a mesma do `dotnet run`, então a tela usa a mesma URL nos dois modos.
- **Front não abria.** O `main.ts` iniciava o app sem o `appConfig` e sem `provideHttpClient`, então o `InsumoService` não podia ser criado.
- **Observado e deixado para a tarefa 5:** com o Angular 21 sem zone.js, a lista chega da API (200) mas a tela fica em "Carregando..." até alguma interação.

## 9. Organização do repositório

- Projeto renomeado para `OrdensProducao.Api` (pastas, `.csproj`, solution e namespaces), sem nome de empresa no código.

- Arquivo `.db` solto na raiz (SQLite gerado localmente, não usado pela API) removido; `*.db` e relatórios de cobertura no `.gitignore`.
- URL da API no front em `src/environments`, trocada por `fileReplacements` no build de desenvolvimento.
- Nenhuma senha de produção no repositório. A única senha versionada é a do SQL Server local do `docker-compose`, que pode ser trocada por `MSSQL_SA_PASSWORD`.

## 3. Regras e validação

- **Camada:** `InsumoValidador` (formato, função pura) e `InsumoService` (regras que precisam de dados, como nome único), que depende de `IInsumoRepository` e não do `DbContext`. O controller só traduz o `Resultado` para HTTP.
- **Espaços sobrando:** normalizo em vez de rejeitar (`"  Farinha   de  trigo "` vira `"Farinha de trigo"`), e o tamanho é medido depois disso.
- **Unidade:** aceita qualquer caixa (`kg`, `ML`) e grava a grafia oficial. Não há ambiguidade porque as seis unidades são diferentes mesmo ignorando a caixa.
- **Custo:** além de > 0 e 2 casas, limitei a 999.999.999,99 para o valor não estourar a coluna `decimal(18,2)` e virar erro 500.
- **DTOs:** `InsumoRequest` não tem `Id`. Um `"id": 999` no corpo é ignorado.
- **Erros:** 400, 404 e 409 em `application/problem+json`. Erros de leitura do JSON (tipo errado, corpo vazio) também saem em português, pelo `InvalidModelStateResponseFactory`.

## 8. Bugs nas ordens de produção

Encontrei lendo o controller e os avisos do compilador (CS4014 e CS8602). Para cada um escrevi um teste de integração e confirmei que ele **falhava no código original** antes de corrigir.

| # | O que acontecia | Correção | Teste |
|---|---|---|---|
| 1 | `SaveChangesAsync()` sem `await`: a resposta saía antes de gravar, com `id = 0`, e o contexto podia ser descartado no meio da gravação. | `await`. | `Criar_ordem_grava_antes_de_responder` |
| 2 | Cancelar um id inexistente dava `NullReferenceException` (500). | 404 em ProblemDetails. | `Cancelar_ordem_inexistente_responde_404` |
| 3 | O POST recebia a entidade: o cliente escolhia `Id` e `Status` (criava ordem já "Cancelada"). | DTO `CriarOrdemRequest`; status sempre "Pendente". | `Criar_ordem_ignora_id_e_status_enviados_pelo_cliente` |
| 4 | Listagem N+1: uma consulta de itens para cada ordem (6 consultas para 5 ordens). | `Include(o => o.Itens)`. | `Listar_ordens_nao_faz_uma_consulta_por_ordem` |
| 5 | A mesma ordem podia ser cancelada várias vezes. | 409 se já estiver cancelada. | `Cancelar_ordem_ja_cancelada_responde_409` |
| 6 | Nenhuma validação: descrição vazia e quantidade negativa eram aceitas. | `OrdemProducaoValidador` com erros por campo. | `Criar_ordem_invalida_responde_400_com_erros_por_campo` |

Para o bug 1 aparecer no teste, um interceptor atrasa o `SaveChangesAsync` em 50 ms. O SQLite em memória responde na hora e esconderia o problema, que no SQL Server de verdade aparece por causa da latência de rede. Os testes 4 e 5 gravam os dados direto no banco, para não dependerem do POST (que tinha o bug 1).

Também encontrei uma diferença de precisão: o modelo declara `Quantidade` com 4 casas, mas a tabela foi criada com 2, e uma quantidade como 0,1234 seria gravada como 0,12. Isso é resolvido na migration da tarefa 2.

## 4, 5 e 6. Tela e busca

- **Estado em signals.** O Angular 21 roda sem zone.js, e a tela antiga alterava campos comuns dentro do `subscribe`, então nada redesenhava quando a API respondia. Com signals e `OnPush`, a tela reage sozinha.
- **Recarga com `switchMap`.** Se a pessoa troca de página ou de busca antes da resposta chegar, a resposta antiga é descartada e não sobrescreve a nova.
- **Busca:** debounce de 350 ms e `distinctUntilChanged`. Digitar "farinha" gera uma chamada, não sete.
- **Paginação no servidor:** valores fora da faixa são ajustados em vez de recusados (página < 1 vira 1, tamanho acima de 50 vira 50). Para uma listagem, devolver algo útil é melhor que devolver 400.
- **Custo digitado no padrão brasileiro.** Campo de texto que aceita `12,50`, `12.50` e `1.234,56`, em vez de `type=number`, que depende do idioma do navegador e não aceita vírgula em todos.
- **Erros da API no campo certo:** as chaves do `errors` do ProblemDetails (`nome`, `unidadeMedida`, `custo`) são as mesmas do formulário. O 409 vai para o campo nome; o 404 na edição sai do modo edição e avisa que o insumo foi excluído por outra pessoa.
- **Exclusão** com confirmação na própria linha, em vez do `confirm()` do navegador.
- **Visual:** topo, lista e formulário lado a lado (empilhados no celular), uma cor de destaque só e tabela com valores alinhados à direita.

## 2. Migrations sem perder histórico

**O problema.** A migration da empresa (`20260306105255_Inicial`, só `Ordens` e `ItensReceita`) tinha sido renomeada e reescrita como `20260319004338_InitialCreate`, já incluindo `Insumos`. Um banco criado com a original tem `Inicial` no histórico. O EF não encontraria essa migration no código e tentaria rodar `InitialCreate`, que falharia ao criar `Ordens` de novo.

**Como ficou o histórico:**
1. `20260306105255_Inicial`: restaurada do commit da empresa. O SQL gerado é idêntico; a única mudança é o namespace C#, por causa da renomeação do projeto. O banco identifica a migration pelo `MigrationId`, que não mudou.
2. `20261215222928_AdicionaInsumos`: cria só o que falta. Tabela `Insumos` (nome com até 100 caracteres e **índice único**, unidade com até 5) e `Quantidade` de `decimal(18,2)` para `decimal(18,4)`, que só aumenta a precisão e corrige a diferença encontrada na tarefa 8.

**Por que o índice único.** A collation padrão do SQL Server não diferencia maiúsculas, então o índice barra "SAL" quando "Sal" já existe, mesmo com duas requisições chegando juntas. Nesse caso o repositório converte o erro do banco em 409, em vez de 500.

**Testado num SQL Server real:**
- Banco criado só com `Inicial`, com uma ordem e um item gravados: aplicou só `AdicionaInsumos`, os dados ficaram, e uma quantidade de 0,1234 passou a ser gravada inteira.
- Banco vazio: a API criou tudo na subida.

**Bancos criados com a `InitialCreate` antiga** (só existiram na minha máquina): o script `scripts/ajustar-banco-initialcreate.sql` deixa o esquema igual ao da `AdicionaInsumos` e troca o histórico, sem apagar dados. Ele para sem alterar nada se encontrar dados incompatíveis. Testei num banco com 13 insumos; rodar de novo não faz nada.

## 7. Testes

- **90 testes no backend:** 75 unitários (validadores e serviços, sem banco e sem HTTP) e 15 de integração (WebApplicationFactory + SQLite em memória, incluindo 400, 409 e 404). **36 no front** (serviço, validadores e componente). Os testes foram escritos junto de cada tarefa, não no fim.
- **Fake em vez de mock** para o `IInsumoRepository`: as regras dependem de estado ("esse nome já existe?", "esse id existe?"). Com uma lista em memória, o teste monta os dados e confere o resultado, sem programar cada chamada. O fake também simula o banco recusando o nome pelo índice único.
- **Cobertura:** coverlet medindo só o namespace `Servicos`, com limite de 80% de linhas que reprova o build. Hoje está em 100% de linhas e ramificações, e os unitários sozinhos já chegam a 100%. Cobertura alta não prova ausência de bug; ela só mostra que nenhuma regra ficou sem teste.
- **`global.json`** fixa o SDK do .NET 8. A máquina de desenvolvimento tinha um SDK 11 preview, que era usado por padrão.
- Depois da tarefa 11 são **123 testes no backend** e **47 no front**: entraram os de login, token inválido, limite de requisições, CORS, cabeçalhos e erro 500 genérico.

## 11. Segurança

Escrevi o script de pentest **antes** de mexer no código e rodei contra o estado anterior, para ter evidência do problema e não só da correção: 13 vulnerabilidades em 23 ataques antes, 0 depois. Detalhes no `PENTEST.md`.

- **JWT com um usuário vindo da configuração**, em vez de um cadastro de usuários: protege as escritas, que é o que o desafio pede, sem criar uma tela de usuários fora do escopo. A senha fica só como hash (PBKDF2 do ASP.NET Identity), e o hash é gerado pela própria API (`--gerar-hash-senha`). Fora de Development a API não sobe sem usuário, hash e chave de 32 caracteres ou mais.
- **Leitura aberta, escrita protegida.** No front, a tela inteira pede login, porque ela existe para manter os insumos.
- **Limite por IP:** 5 logins e 30 escritas por minuto, configuráveis. O limite vem antes da autenticação, então tentativas sem token também contam.
- **Corpo de até 64 KB**, checado pelo `Content-Length` e no Kestrel, com 413 em ProblemDetails.
- **401, 413, 429 e 500 no mesmo formato** dos outros erros (ProblemDetails), com mensagem em português e sem detalhe interno.
- **CSP no front:** precisei desligar o CSS crítico inline do build de produção, porque ele usa um `onload` inline que a CSP bloquearia e a página ficaria sem estilo. Conferi isso no navegador com o build de produção.
- **Dependências:** o `npm audit` e o `dotnet list package --vulnerable` acharam vulnerabilidades conhecidas, inclusive no Angular que vai para o navegador. Subi só versões de patch (EF Core 8.0.5 para 8.0.11, Angular 21.2.5 para 21.2.27). O que sobrou está só nas ferramentas de build e no SQLite dos testes, e está explicado no `PENTEST.md`.

## 12. CI

- **Três jobs:** API, front e Docker. API e front rodam em paralelo; o Docker só roda se os dois passarem, porque é o mais lento.
- **O CI cobra o mesmo que eu cobro localmente:** os mesmos comandos do Manual, com o limite de 80% de cobertura e a checagem de pacotes vulneráveis reprovando o build. Pacote vulnerável reprova só no que vai para produção (API e dependências do navegador); o resto aparece no log, pelo motivo explicado no `PENTEST.md`.
- **Job do Docker:** na minha máquina não há Docker, então o CI é onde o `docker compose` roda de verdade. Ele sobe tudo do zero, como alguém que acabou de clonar, e testa login, cadastro e CSP. Esse teste de fumaça eu rodei localmente contra a API e o front sem Docker, inclusive para confirmar que ele reprova quando algo dá errado.
- **Permissões mínimas** (`contents: read`), e um push novo cancela a execução anterior da mesma branch.

## Tempo gasto

| Tarefa | Tempo |
|---|---|
| Exploração do projeto | a preencher |
| 1. Projeto sobe do zero | a preencher |
| 9. Organização do repositório | a preencher |
| 3. Regras e validação | a preencher |
| 8. Bugs nas ordens de produção | a preencher |
| 4, 5 e 6. Tela, busca e paginação | a preencher |
| 2. Migrations | a preencher |
| 7. Testes | a preencher |
| 11. Segurança e pentest | a preencher |
| 12. CI | a preencher |

## Uso de IA

- Usei o Claude Code para explorar o repositório e o histórico do Git, e para escrever junto comigo os arquivos de Docker, a configuração por ambiente e este Manual. Revisei e testei cada mudança localmente antes do commit.
