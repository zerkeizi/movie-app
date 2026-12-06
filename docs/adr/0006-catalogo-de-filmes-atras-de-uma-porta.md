# Catálogo de filmes atrás de uma porta, com id neutro

O fornecedor de filmes (hoje, a TMDB) pode mudar algum dia. Por isso ele fica atrás de uma interface `IFilmCatalog`, declarada no Domain e com tipos próprios (`CatalogFilm`, `CatalogSearchPage`). O único adaptador, `TmdbFilmCatalog`, fica na Infrastructure, e a ligação entre os dois é feita só na DI da Api. O Film guarda um `catalog_id` em texto, sem citar o fornecedor (é texto porque cada fornecedor tem seu formato de id), e a API pública expõe o mesmo id (`/films/{catalogId}`). O Film também guarda o `imdb_id` quando o catálogo o informa, porque é o id que praticamente todos os catálogos aceitam. E o pôster é guardado como URL completa (`poster_url`), e não como um caminho que só funciona com o CDN da TMDB.

Na etapa 6 a interface tinha sido descartada, porque o único ganho seria trocar a implementação nos testes, e o WireMock já resolvia isso. Ela passou a valer a pena quando apareceu uma variação real (o fornecedor pode mudar) e uma direção de dependência a proteger (o Domain não deve conhecer o fornecedor). O critério: interface só onde há variação real ou uma dependência a inverter, não por reflexo.

## Consequences

Trocar de fornecedor continua exigindo uma migração de dados, porque cada `catalog_id` precisa ser mapeado para o id do novo catálogo. O `imdb_id` reduz isso a um `UPDATE` com join, mas só para os filmes que o têm. Filmes gravados antes desta decisão ficam sem ele até serem atualizados. O tamanho do pôster fica fixo na URL gravada (w342), e uma mudança de domínio do CDN exige um `UPDATE` nas URLs.
