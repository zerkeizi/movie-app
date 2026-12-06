# Cópia local mínima do Film; o resto vem da TMDB na hora

Guardamos localmente só o necessário para mostrar Diary, Feed e perfil sem depender da TMDB estar no ar: o id da TMDB (único), o título em pt-BR, o título original, o ano e o caminho do pôster. O registro é criado (upsert) na primeira vez que alguém registra o filme. Busca, sinopse, elenco e os demais detalhes são consultados na TMDB na hora, sempre pelo back-end, para que a chave da TMDB nunca chegue ao front. A exceção são as imagens, que o front carrega direto do CDN da TMDB.

## Consequences

Os dados locais podem ficar desatualizados em relação à TMDB, por exemplo com uma tradução nova do título ou um pôster trocado. Isso foi aceito no v1.

> Os campos guardados foram atualizados pelo [ADR 0006](0006-catalogo-de-filmes-atras-de-uma-porta.md): o id da TMDB virou `catalog_id`, o caminho do pôster virou `poster_url` (URL completa) e entrou o `imdb_id`.
