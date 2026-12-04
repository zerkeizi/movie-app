# Um Diary Entry por vez que se assiste, com Rewatch calculado

Diferente do `reading-app` (que tem índice único em `user_id, book_id`), o Filmog cria um Diary Entry para cada vez que o usuário assiste a um filme, e não há unicidade por usuário e filme. A única exceção é que existe no máximo um registro sem Watch Date por usuário e filme. Rating e Review ficam no próprio registro, de modo que cada vez assistida pode ter a sua opinião, e a Current Rating é derivada do registro mais recente, na ordem do Diary, que tenha nota. Rewatch nunca fica gravado: é calculado como "não é o primeiro registro do usuário para o filme", então ele se mantém correto quando alguém adiciona um registro mais antigo depois.

## Considered Options

- **Nota e review por usuário e filme, com registros guardando só datas**: rejeitada, porque perde a opinião de cada vez que o filme foi assistido.
- **Rewatch como marcação manual**: rejeitada, porque pode contradizer o próprio Diary. O caso de "assisti antes de usar o app" é resolvido com um registro sem data.
