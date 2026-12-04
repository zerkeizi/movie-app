# Ids como Guid v7 gerados no Domain

Todas as entidades usam `Guid` como chave primária, gerado no Domain com `Guid.CreateVersion7()` no momento em que a entidade é criada, e não um `int` auto-incremento gerado pelo banco. Assim a entidade já nasce com identidade (sem precisar de um round-trip ao banco), os ids não podem ser enumerados em URLs públicas (`/entries/123`, `/entries/124`…), e por serem ordenados no tempo (v7) não fragmentam os índices como o Guid v4 aleatório. Também combinam com o ASP.NET Core Identity. O preço são URLs mais longas.

## Consequences

O `TmdbId` do Film é uma coluna única separada, e não a chave primária, para que o modelo não fique amarrado aos ids da TMDB.
