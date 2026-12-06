# Filmog

Diário de filmes no estilo Letterboxd. Usuários registram filmes que assistiram
(inclusive reassistidos), escrevem reviews, e seguem outros usuários.
Os filmes vêm da API da TMDB.

**Objetivo principal: aprender .NET.** Eu venho de JavaScript (Node/React), PHP. Uns meses atrás eu desenvolvi um projeto com intenção de aprender Rails (reading-app), que serve de referência. Velocidade de entrega importa menos do que eu entender cada linha.

## Como trabalhar comigo

- **Plan mode para cada funcionalidade nova.** Escreva o plano, liste as dúvidas
  em aberto e só comece a codar depois da minha aprovação.
- **Uma etapa por vez.** Pare ao fim de cada etapa para eu revisar, testar e
  commitar antes de seguir.
- **Modo mentor.** Ao sugerir código, explique os conceitos de C#/.NET que
  aparecem nele (DI, async/await, LINQ, records, nullable reference types,
  middlewares etc.). Sempre que fizer sentido, compare com o equivalente em
  JavaScript/Node (prioridade) ou PHP ("isso é o equivalente ao Express
  middleware / axios / Laravel Policy"). Use o Rails (reading-app) só quando a
  comparação com o projeto de referência for realmente útil — as nuances do
  Rails não estão frescas na minha memória.
- **Prefira o caminho idiomático de .NET**, mesmo que eu peça algo do jeito
  "JavaScript ou PHP". Se eu estiver trazendo um vício de outra stack, me avise.
- **Não adicione pacotes NuGet sem perguntar.** Explique por que o pacote é
  necessário e se existe alternativa nativa.
- Antes de dar uma etapa como concluída, rode o build e os testes.
- Estarei usando grills-with-docs pra termos um melhor entendimento do projeto

## Stack

- .NET 10 (LTS), C#, ASP.NET Core (API REST)
- Entity Framework Core + PostgreSQL
- ASP.NET Core Identity (autenticação)
- Front-end: React + TypeScript + Vite (projeto separado em `web/`)
- Testes: xUnit, `WebApplicationFactory`, WireMock.Net
- Resiliência HTTP: `Microsoft.Extensions.Http.Resilience`
- Docker Compose para o ambiente de desenvolvimento

## Estrutura

```
src/
  Filmog.Api/             # Endpoints, configuração, DI, middlewares
  Filmog.Domain/          # Entidades e regras de negócio (sem dependências externas)
  Filmog.Infrastructure/  # EF Core, DbContext, migrations, clients HTTP (TMDB)
tests/
  Filmog.UnitTests/
  Filmog.IntegrationTests/
web/                       # React + Vite
```

`Domain` não referencia nenhum outro projeto. `Infrastructure` referencia `Domain`.
`Api` referencia os dois e é o único lugar onde a injeção de dependência é configurada.

## Comandos

```bash
docker compose up -d db                       # sobe o PostgreSQL
dotnet tool restore                           # instala as tools locais (dotnet-ef)
dotnet build
dotnet test                                   # exige o db do Compose no ar (usa o banco filmog_test)
dotnet user-secrets set "Tmdb:AccessToken" "<token v4 da TMDB>" --project src/Filmog.Api  # 1x por máquina; sem ele a API não sobe
dotnet run --project src/Filmog.Api
dotnet ef migrations add <Nome> -p src/Filmog.Infrastructure -s src/Filmog.Api
dotnet ef database update -p src/Filmog.Infrastructure -s src/Filmog.Api
```
