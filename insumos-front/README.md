# Tela de insumos

Interface em Angular 21 para cadastrar, buscar e editar insumos pela API deste repositório.

## Rodar

Com a API no ar em `http://localhost:5188` (veja o [Manual.md](../Manual.md)):

```bash
npm ci
npm start
```

A tela abre em http://localhost:4200. O endereço da API fica em `src/environments`.

## Testar e compilar

```bash
npx ng test --watch=false
npx ng build --configuration production
```

## Organização

| Caminho | Conteúdo |
|---|---|
| `src/app/pages/entrar` | Login |
| `src/app/pages/insumos` | Lista, busca, paginação, formulário e validadores |
| `src/app/services` | Chamadas à API, token no cabeçalho, rota protegida e tradução dos erros por campo |
| `src/app/models` | Tipos trocados com a API |
| `nginx.conf` | Servidor de produção, com CSP e cabeçalhos de segurança |

As escolhas de tela, como signals com `OnPush` e a espera na busca, estão explicadas no [DECISOES.md](../DECISOES.md).
