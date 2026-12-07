# Filmog

Diário de filmes: usuários registram cada vez que assistem a um filme, dão nota, escrevem reviews e seguem outros usuários para acompanhar o que eles assistem.

## Linguagem

### Filmes

**Catalog** (Catálogo):
A fonte externa de onde vêm os filmes e seus dados (hoje, a TMDB). O Filmog não mantém um catálogo próprio: busca nele e guarda só o mínimo dos filmes registrados.
_Evite_: TMDB (quando se fala do conceito, e não do fornecedor), provider, API de filmes

**Film** (Filme):
Um filme do Catalog que já foi registrado por pelo menos um usuário no Filmog, identificado pelo seu **Catalog Id**, o id dele no Catalog.
_Evite_: Movie, título, obra, Tmdb Id (para o Catalog Id)

### Diário

**Diary Entry** (Registro):
Uma vez em que um usuário assistiu a um filme. Assistir de novo gera um novo registro, e o mesmo filme pode ter vários registros do mesmo usuário, mas no máximo um sem Watch Date.
_Evite_: Log, watch, sessão, visualização

**Watch Date** (Data em que assistiu):
Quando o filme de um Diary Entry foi assistido. Pode ser uma data completa, só ano e mês, só o ano, ou nenhuma (quando a pessoa sabe que assistiu, mas não sabe quando). Nunca está no futuro.
_Evite_: Watched at, viewing date, data do registro

**Diary** (Diário):
Todos os Diary Entries de um usuário, em ordem cronológica de Watch Date. Registros sem data vêm primeiro e, dentro de um mesmo período, o menos preciso vem antes (`2015` → `2015-03` → `2015-03-10`).
Ao ser exibido, o Diary aparece na ordem inversa: do mais recente para o mais antigo, com os registros sem data por último.
_Evite_: Histórico, log, timeline

**Rewatch**:
Um Diary Entry que não é o primeiro, na ordem do Diary, de um usuário para aquele filme. É sempre calculado a partir dos outros registros, e nunca é declarado pelo usuário.
_Evite_: Reassistido, revisto, repeat

**Films This Year** (Filmes no ano):
Quantos filmes diferentes um usuário assistiu no ano corrente, segundo os Watch Dates do seu Diary. Um filme visto várias vezes no ano conta uma vez, e registros sem Watch Date não entram.
_Evite_: registros do ano, assistidos no ano (quando se quer dizer registros)

**Rating** (Nota):
Avaliação opcional de 0,5 a 5 estrelas, em passos de meia estrela, dada em um Diary Entry.
_Evite_: Rate, score, estrelas

**Current Rating** (Nota atual):
A nota de um usuário para um filme: a Rating do Diary Entry mais recente, na ordem do Diary, que tenha Rating.
_Evite_: Nota final, nota média, nota do filme

**Review**:
Texto opcional escrito pelo usuário em um Diary Entry. Não existe Review fora de um registro.
_Evite_: Resenha, comentário, crítica

### Social

**User** (Usuário):
Uma pessoa com conta no Filmog. Publicamente é identificada pelo seu **Username**, único e imutável, e exibida pelo seu **Display Name**, que é livre.
_Evite_: Member, account, profile, perfil

**Follow** (Seguir):
Relação unidirecional em que um usuário (o **Follower**) acompanha a atividade de outro (o **Followee**), sem precisar de aprovação nem de reciprocidade.
_Evite_: Amizade, conexão, inscrição

**Feed**:
Os Diary Entries dos usuários que eu sigo, do mais recentemente registrado para o mais antigo, sem levar em conta a data em que o filme foi assistido.
_Evite_: Timeline, atividade, mural
