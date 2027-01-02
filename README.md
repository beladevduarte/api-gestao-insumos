# Gestão de Insumos e Ordens de Produção

[![CI](https://github.com/beladevduarte/api-gestao-insumos/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/beladevduarte/api-gestao-insumos/actions/workflows/ci.yml)

API em .NET 10 com Entity Framework Core e SQL Server, e tela em Angular, para cadastrar insumos (matérias-primas) e gerenciar ordens de produção.

Foi um desafio técnico em duas etapas. Recebi o módulo de ordens de produção, com bugs, e fiz sobre ele a primeira versão do cadastro de insumos. Na segunda etapa, em 2 dias, evoluí o conjunto para o nível de produção: regras no servidor, testes, segurança e CI. Cada bug das ordens ganhou primeiro um teste que falhava no código original.

**Stack:** C# / .NET 10 · ASP.NET Core · EF Core · SQL Server · Angular 21 · xUnit · Docker · GitHub Actions

![Tela de insumos: lista com nome, unidade e custo, busca por nome e o formulário de cadastro ao lado](docs/cadastro-de-insumos.png)

Os insumos da imagem são dados de exemplo.

## O resultado

| | Antes da segunda etapa | Depois |
|---|---|---|
| Regras de negócio | A API só conferia se nome e unidade estavam preenchidos | No servidor, com erros em ProblemDetails, em português |
| Testes | Só os arquivos iniciais do Angular, que não compilavam | 217 (168 na API, 6 deles contra um SQL Server real, e 49 no front), com 100% da camada de regras coberta e o build reprovando abaixo de 80% |
| Segurança | Escrita aberta, CORS `*` | JWT nas escritas, limite de requisições, CORS restrito e CSP |
| Teste de invasão | 13 de 23 testes reprovados (3 deles por ainda não existir login) | 0 reprovados, com as saídas de antes e depois no repositório |
| Dependências vulneráveis | 5 na API e 6 no código do navegador | 0 nos dois |
| Como roda | Passo a passo manual, editando a connection string no arquivo | Docker Compose e CI com três jobs: API, front e imagem |

## Bugs encontrados nas ordens de produção

| O que acontecia | Correção |
|---|---|
| `SaveChangesAsync()` sem `await`: respondia antes de gravar, com `id = 0` | `await` |
| Cancelar um id inexistente dava erro 500 | 404 |
| O cliente escolhia `Id` e `Status` ao criar uma ordem | DTO; status sempre "Pendente" |
| N+1: 6 consultas para listar 5 ordens | `Include` |
| A mesma ordem podia ser cancelada várias vezes | 409 |
| Descrição vazia e quantidade negativa eram aceitas | Validação com erro por campo |

Como cada um foi encontrado está no [DECISOES.md](DECISOES.md).

## Rodar

```bash
docker compose up --build
```

- Tela: http://localhost:4200
- API e Swagger: http://localhost:5188/swagger

O passo a passo completo, sem Docker, com configuração por ambiente e testes, está no [Manual.md](Manual.md).

## Documentos

| Arquivo | Conteúdo |
|---|---|
| [Manual.md](Manual.md) | Como rodar a API, o banco, a tela e os testes do zero |
| [DECISOES.md](DECISOES.md) | Escolhas e motivos, bugs corrigidos nas ordens de produção, o que ficou de fora, tempo e uso de IA |
| [PENTEST.md](PENTEST.md) | Teste de invasão: ataques, resultados antes e depois das correções e riscos aceitos |

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `src/OrdensProducao.Api` | API REST |
| `tests/OrdensProducao.Api.Tests` | Testes unitários e de integração (xUnit) |
| `insumos-front` | Tela em Angular |
| `pentest` | Script do teste de invasão e resultados |
| `scripts` | Script de ajuste para bancos antigos |
| `.github/workflows` | Integração contínua (GitHub Actions) |
