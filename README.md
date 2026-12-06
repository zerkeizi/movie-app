# Filmog

Diário de filmes no estilo Letterboxd. Os usuários registram cada vez que assistem a um filme (inclusive quando reassistem), dão nota, escrevem reviews e seguem outros usuários para acompanhar o que eles andam vendo. Os dados dos filmes vêm de um catálogo externo, que hoje é a [TMDB](https://www.themoviedb.org/).

É um projeto de estudo, feito para aprender .NET. Por isso o código prefere o caminho idiomático do ecossistema e é comentado para fins didáticos.

> 🚧 **Em desenvolvimento.** Já existem autenticação, follow e busca/detalhes de filmes. Diário, Feed, perfil, front-end e deploy ainda estão por vir, então este README vai mudar.

## Stack

| Camada | Tecnologia |
|---|---|
| Runtime | .NET 10 (LTS), C# |
| API | ASP.NET Core Minimal APIs, ProblemDetails (RFC 9457), OpenAPI |
| Persistência | Entity Framework Core 10 + PostgreSQL 18 (Npgsql, convenção snake_case) |
| Autenticação | ASP.NET Core Identity, com cookie de sessão HttpOnly |
| Integração externa | API da TMDB via `IHttpClientFactory`, com resiliência por `Microsoft.Extensions.Http.Resilience` (Polly) |
| Testes | xUnit, `WebApplicationFactory`, WireMock.Net |
| Ambiente | Docker Compose (só o banco; a API roda no host) |
| Front-end *(planejado)* | React + TypeScript + Vite, em `web/` |

## Arquitetura

O projeto segue uma separação em camadas inspirada em DDD ("DDD-lite") e em arquitetura hexagonal:

```
src/
  Filmog.Domain/          # Entidades, value objects e regras de negócio. Não depende de nada.
  Filmog.Infrastructure/  # EF Core (DbContext, configurações, migrations), Identity e o adaptador da TMDB.
  Filmog.Api/             # Endpoints, DI, middlewares e tratamento de erros. É a raiz de composição.
tests/
  Filmog.UnitTests/         # Regras do Domain.
  Filmog.IntegrationTests/  # API em memória + PostgreSQL real + TMDB falsa (WireMock).
docs/adr/                 # Registros de decisões de arquitetura.
GLOSSARY.md               # Linguagem do domínio (termos canônicos).
```

Direção das dependências:

- `Domain` ← `Infrastructure` ← `Api`;
- o `Domain` não referencia nenhum projeto nem pacote;
- a injeção de dependência é configurada **somente** no `Api` (`Program.cs`).

## Padrões e decisões

- **Entidades ricas**: setters privados, fábricas estáticas (`Create`) e invariantes validadas no próprio Domain.
- **Value objects** como `sealed record` com construtor privado: `Username`, `DisplayName`, `Rating`, `WatchDate`, `Review`.
- **Erros de domínio viram 400** através de `IExceptionHandler` + ProblemDetails. Falha do catálogo externo vira 503.
- **Agregados se referenciam só por id**.
- **Ids Guid v7** gerados no Domain. Tabelas de relação, como `follows`, usam chave composta (ADR 0004).
- **Um registro de diário para cada vez que o filme foi assistido**. O "Rewatch" é calculado, não armazenado (ADR 0001).
- **Data assistida com precisão variável** (dia, mês, ano ou desconhecida) (ADR 0003).
- **Cópia local mínima do filme**. O resto é consultado no catálogo na hora, sempre pelo back-end (ADR 0002).
- **Catálogo atrás de uma porta** (`IFilmCatalog`). O adaptador da TMDB fica na Infrastructure, e trocar de fornecedor significa escrever outro adaptador.
- **`TimeProvider` injetado**: o Domain recebe "hoje/agora" por parâmetro, o que deixa o tempo testável.
- **Options pattern com validação no startup**: sem a configuração obrigatória, a API não sobe.
- **Segredos fora do repositório**: user-secrets em desenvolvimento, variáveis de ambiente em produção.

Detalhes e trade-offs estão em [`docs/adr/`](docs/adr/). O vocabulário do domínio está em [`GLOSSARY.md`](GLOSSARY.md).

## Como rodar

Pré-requisitos:

- .NET SDK 10 (a versão está fixada em `global.json`);
- Docker;
- um token v4 da TMDB ("API Read Access Token").

```bash
docker compose up -d db                       # sobe o PostgreSQL
dotnet tool restore                           # instala as tools locais (dotnet-ef)
dotnet ef database update -p src/Filmog.Infrastructure -s src/Filmog.Api   # aplica as migrations

# 1x por máquina; sem o token a API não sobe
dotnet user-secrets set "Tmdb:AccessToken" "<token v4 da TMDB>" --project src/Filmog.Api

dotnet run --project src/Filmog.Api
```

A API sobe em `http://localhost:5080`. Para conferir:

- health check: `GET /health`;
- documento OpenAPI (só em Development): `GET /openapi/v1.json`;
- exemplos de requisições: `src/Filmog.Api/Filmog.Api.http`.

## Como testar

```bash
docker compose up -d db   # os testes de integração usam o banco filmog_test no mesmo container
dotnet build
dotnet test
```

Os testes não precisam do token da TMDB, porque ela é simulada com WireMock.

## Migrations

```bash
dotnet ef migrations add <Nome> -p src/Filmog.Infrastructure -s src/Filmog.Api
dotnet ef database update -p src/Filmog.Infrastructure -s src/Filmog.Api
```

Revise sempre a migration gerada: o EF não detecta renomeações de colunas e pode gerar *drop + add*, o que perde dados.

## Roadmap

- [x] Scaffold, EF Core + PostgreSQL, Identity
- [x] Domain: Film, Diary Entry, Watch Date, Rating, Review
- [x] Follow
- [x] Cliente da TMDB, com busca e detalhes de filmes
- [ ] Diário, Feed e perfil (seguidores/seguidos, contadores, paginação)
- [ ] Front-end React em `web/`
- [ ] Deploy (Dockerfiles multi-stage, HTTPS, rate limiting)
