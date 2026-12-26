# Manual de Execução - Cadastro de Insumos

Este documento descreve como executar a aplicação de Cadastro de Insumos, composta por **backend (.NET 10)**, **banco SQL Server** e **frontend (Angular)**. Todos os comandos partem da raiz do repositório.

## Tecnologias Utilizadas

- .NET 10 (API REST)
- Entity Framework Core
- SQL Server
- Angular
- Swagger (documentação da API)
- Docker Compose (ambiente local)

## Pré-requisitos

- Para a opção 1: [Docker Desktop](https://www.docker.com/products/docker-desktop/) (ou Docker Engine com o plugin `compose`).
- Para a opção 2: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [Node.js 22 ou superior](https://nodejs.org/) e um SQL Server (pode ser o do próprio Docker).

## Opção 1: tudo com Docker

```bash
docker compose up --build
```

O comando sobe três serviços:

| Serviço | Endereço |
|---|---|
| Tela (Angular) | http://localhost:4200 |
| API + Swagger | http://localhost:5188/swagger |
| SQL Server | `localhost,14333` (usuário `sa`) |

O banco `InsumosDb` e as tabelas são criados automaticamente quando a API sobe. A API só inicia depois que o SQL Server está respondendo.

Para parar: `docker compose down`. Para parar e apagar os dados do banco: `docker compose down -v`.

## Acesso

Consultar insumos e ordens é aberto. Cadastrar, editar, excluir e cancelar exigem login, e a tela pede login antes de abrir.

Em desenvolvimento (Docker ou `dotnet run`) o usuário é **`admin`** e a senha é **`Senha@Dev2026`**. Essas credenciais valem só no ambiente local.

No Swagger: chame `POST /api/auth/login`, copie o `token` da resposta, clique em **Authorize** e cole o token.

## Opção 2: rodando API e tela na máquina

### 1. Banco de dados

Escolha uma das formas:

**a) SQL Server no Docker (recomendado).** Sobe só o banco; a API em modo Development já aponta para ele.

```bash
docker compose up -d db
```

**b) SQL Server instalado na máquina.** Informe a connection string pela variável de ambiente antes de rodar a API, sem editar nenhum arquivo:

```powershell
# PowerShell
$env:ConnectionStrings__DefaultConnection = "Server=localhost\SQLEXPRESS;Database=InsumosDb;Trusted_Connection=True;TrustServerCertificate=True;"
```

```bash
# bash
export ConnectionStrings__DefaultConnection="Server=localhost;Database=InsumosDb;User Id=sa;Password=SUA_SENHA;TrustServerCertificate=True;"
```

### 2. API

```bash
dotnet run --project src/OrdensProducao.Api --launch-profile http
```

A documentação interativa fica em http://localhost:5188/swagger. Na subida, a API cria o banco (se não existir) e aplica as migrations pendentes.

A API ocupa este terminal enquanto estiver no ar; `Ctrl+C` encerra.

### 3. Tela

Abra **outro terminal** na raiz do repositório:

```bash
cd insumos-front
npm ci
npm start
```

Acesse http://localhost:4200.

## Configuração por ambiente

| Configuração | Onde | Padrão |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | variável de ambiente ou `appsettings.{Ambiente}.json` | Development: SQL Server do Docker (`localhost,14333`). Fora de Development não há valor padrão: a API não sobe sem ela. |
| `Database__AplicarMigrationsAoIniciar` | variável de ambiente ou appsettings | `true` |
| `MSSQL_SA_PASSWORD` | variável de ambiente lida pelo `docker-compose.yml` | senha de desenvolvimento definida no compose |
| `Auth__Usuario` | variável de ambiente | Development: `admin`. Fora de Development a API não sobe sem ela. |
| `Auth__SenhaHash` | variável de ambiente | Development: hash de `Senha@Dev2026`. Fora de Development a API não sobe sem ela. |
| `Auth__ChaveJwt` | variável de ambiente | Development: chave local. Fora de Development é obrigatória, com pelo menos 32 caracteres. |
| `Auth__MinutosDeValidade` | variável de ambiente ou appsettings | `60` |
| `Cors__OrigensPermitidas__0` | variável de ambiente ou appsettings | `http://localhost:4200` |
| `RateLimit__LoginPorMinuto` / `RateLimit__EscritasPorMinuto` | variável de ambiente ou appsettings | `5` / `30` por IP |
| `RateLimit__RequisicoesPorMinuto` | variável de ambiente ou appsettings | `300` por IP, somando leitura e escrita |
| `Proxy__RedesConfiaveis__0` | variável de ambiente ou appsettings | vazio. Atrás de proxy, a rede dele (ex.: `10.0.0.0/8`), para o limite usar o IP do cliente |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | variável de ambiente | vazio (desligado). Endereço do coletor OpenTelemetry que recebe rastros e métricas |

As senhas e a chave que aparecem no `docker-compose.yml` e no `appsettings.Development.json` valem só para o ambiente local. Em produção, connection string, usuário, hash da senha e chave JWT vêm sempre de variável de ambiente.

### Senha e chave para produção

O hash da senha é gerado pela própria API, sem subi-la. A senha é digitada no terminal e não fica no histórico:

```bash
dotnet run --project src/OrdensProducao.Api -- --gerar-hash-senha
```

A chave JWT pode ser qualquer texto aleatório com 32 caracteres ou mais, por exemplo:

```powershell
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
```

### Segurança

O teste de invasão, o que foi corrigido e os riscos aceitos estão no [PENTEST.md](PENTEST.md).

### Verificação de saúde

| Endereço | Responde 200 quando |
|---|---|
| `/health/live` | a API está de pé (não consulta o banco) |
| `/health/ready` | a API está de pé e o banco responde; senão, 503 |

### Edição simultânea

Consultar, cadastrar ou editar um insumo devolve o cabeçalho `ETag` com a versão dele (também em `versao`, no corpo). Quem envia esse valor em `If-Match` no `PUT` ou no `DELETE` recebe 412 se outra pessoa alterou o insumo antes, e nada é gravado. O cabeçalho é opcional; a tela sempre envia.

A versão é um número que a API soma a cada alteração, e não um `rowversion`, para funcionar igual no SQL Server e no SQLite dos testes. Em troca, um `UPDATE` feito direto no banco não sobe a versão.

### Listagens

`GET /api/insumos` e `GET /api/ordemproducao` respondem `{ itens, total, pagina, tamanho }`, com no máximo 50 por página. A listagem de ordens devolvia antes um array com todas elas.

### Aplicar migrations manualmente (opcional)

Com mais de uma instância da API, desligue as migrations na subida (`Database__AplicarMigrationsAoIniciar=false`) e aplique-as uma vez por deploy, com a mesma configuração da API. O comando atualiza o banco e sai:

```bash
dotnet OrdensProducao.Api.dll --aplicar-migrations
```

Em desenvolvimento, também dá para usar o `dotnet ef`:

```bash
dotnet tool install --global dotnet-ef --version 8.*
dotnet ef database update --project src/OrdensProducao.Api
```

### Banco já existente

- **Criado com a migration original (`Inicial`)**: basta subir a API ou rodar `dotnet ef database update`. Só a migration `AdicionaInsumos` é aplicada, e os dados existentes são mantidos.
- **Criado com a migration antiga `InitialCreate`** (versões de desenvolvimento anteriores): rode uma vez o script abaixo no banco e depois suba a API normalmente.

```bash
sqlcmd -S SEU_SERVIDOR -d SEU_BANCO -E -C -f 65001 -i scripts/ajustar-banco-initialcreate.sql
```

## Testes

Os testes não precisam de SQL Server nem de Docker: os de integração sobem a API em memória com SQLite. Um grupo à parte usa um SQL Server de verdade, quando informado.

```bash
# Backend: unitários (regras) e integração (API)
dotnet test

# Backend com relatório de cobertura da camada de regras (falha se ficar abaixo de 80%)
dotnet test -p:CollectCoverage=true

# Backend incluindo os testes contra SQL Server (concorrência e migrations).
# Sem a variável, eles aparecem como ignorados. Cada execução cria e apaga o próprio banco.
TESTES_SQLSERVER="Server=localhost,14333;User Id=sa;Password=Insumos@Dev2026;TrustServerCertificate=True" dotnet test

# Front: serviço, validadores e componente
cd insumos-front
npm ci
npx ng test --watch=false
```

O relatório de cobertura sai no console e em `coverage/coverage.cobertura.xml`. A versão do SDK fica fixada no .NET 10 pelo `global.json`.

## Integração contínua

O workflow `.github/workflows/ci.yml` roda a cada push em `main` e `evolucao` e em todo pull request para `main`:

| Job | O que faz | Reprova quando |
|---|---|---|
| API | build em Release, testes com cobertura (também contra um SQL Server), lista de pacotes vulneráveis | build ou teste falha, cobertura das regras abaixo de 80%, ou a API tem pacote vulnerável |
| Front | `npm ci`, `npm audit`, testes, build de produção | teste ou build falha, ou um pacote que vai para o navegador tem vulnerabilidade |
| Docker | sobe banco, API e tela com `docker compose` a partir do zero e testa login, cadastro e CSP | algo não sobe ou não responde como esperado |

O relatório de cobertura fica disponível como artefato da execução.

## Funcionalidades

- Login (JWT) para as operações de escrita
- Cadastro de insumos
- Listagem de insumos, com busca por nome e paginação
- Edição de insumos
- Exclusão de insumos

## Estrutura da Solução

- **Backend** (`src/OrdensProducao.Api`): API REST responsável pelo gerenciamento dos dados e persistência no banco SQL Server
- **Testes do backend** (`tests/OrdensProducao.Api.Tests`): xUnit, unitários e de integração
- **Frontend** (`insumos-front`): interface SPA em Angular consumindo a API
- **`docker-compose.yml`**: ambiente local completo (banco, API e tela)

## Observações

- Projeto desenvolvido seguindo padrão REST
- Integração completa entre frontend e backend
- Versionamento com Git utilizando commits semânticos
- Documentação da API disponível via Swagger
