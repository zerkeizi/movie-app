# Ids como Guid v7 gerados no Domain

Todas as entidades usam `Guid` como chave primária, gerado no Domain com `Guid.CreateVersion7()` no momento em que a entidade é criada, e não um `int` auto-incremento gerado pelo banco. Assim a entidade já nasce com identidade (sem precisar de um round-trip ao banco), os ids não podem ser enumerados em URLs públicas (`/entries/123`, `/entries/124`…), e por serem ordenados no tempo (v7) não fragmentam os índices como o Guid v4 aleatório. Também combinam com o ASP.NET Core Identity. O preço são URLs mais longas.

## Consequences

O `TmdbId` do Film é uma coluna única separada, e não a chave primária, para que o modelo não fique amarrado aos ids da TMDB.

## Exceção: tabelas de relação

Uma relação identificada apenas pelo próprio par, sem dados ou vida próprios (como `follows`, a "tabela pivot" entre dois usuários), usa **chave primária composta** com as duas FKs, e não tem coluna id. Um id não teria uso: nenhuma rota nem tabela aponta para a relação, e um índice único no par seria necessário de qualquer forma. A PK composta já entrega a identidade e a unicidade. Se um dia a relação virar um recurso por conta própria (referenciada por outra tabela ou exposta em uma URL), ela passa a ter um Guid v7 como as demais entidades.
