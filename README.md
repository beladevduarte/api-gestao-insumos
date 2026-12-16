# Gestão de Insumos e Ordens de Produção

API em .NET 8 com Entity Framework Core e SQL Server, e tela em Angular, para cadastrar insumos (matérias-primas) e gerenciar ordens de produção.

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
