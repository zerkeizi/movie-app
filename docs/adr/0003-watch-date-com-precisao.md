# Watch Date com precisão variável: date normalizada + coluna de precisão

Um Watch Date pode ser uma data completa, só ano e mês, só o ano, ou nenhuma. No banco ele é guardado como `watched_on date NULL`, normalizada para o início do período (`2015` vira `2015-01-01`), mais uma coluna de precisão (`Year`, `Month` ou `Day`). No Domain, as duas colunas formam um único value object `WatchDate`. Assim o Postgres garante que a data existe, a ordem do Diary sai de `ORDER BY watched_on NULLS FIRST, precision`, e consultas por período usam índice normalmente.

## Considered Options

- **Três colunas que podem ser nulas (ano, mês, dia)**: rejeitada, porque o banco não valida datas impossíveis (como 30 de fevereiro) e consultas por intervalo ficam desajeitadas.
