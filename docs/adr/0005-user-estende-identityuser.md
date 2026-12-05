# User estende IdentityUser na Infrastructure; o Domain referencia usuários só por id

O usuário é a classe `User : IdentityUser<Guid>`, que fica na Infrastructure e acrescenta o Display Name aos campos de autenticação do ASP.NET Core Identity. Não existe uma entidade User no Domain: as entidades do domínio guardam apenas o `UserId`, e as regras de Username e Display Name ficam em value objects do Domain, usados no cadastro. Escolhemos isso porque mantém uma tabela só (`users`), aproveita o índice único do Identity sobre o username normalizado (que já dá a unicidade sem diferenciar maiúsculas de minúsculas) e evita sincronizar duas tabelas para a mesma pessoa, já que as regras de domínio que envolvem o usuário são poucas.

## Considered Options

- **Entidade User no Domain + conta separada do Identity (1:1):** rejeitada por enquanto. Isola melhor o Domain e sobreviveria a uma troca do Identity por um provedor externo, mas dobra as tabelas e exige criar as duas numa transação.

## Consequences

- A tabela herda cerca de 15 colunas do Identity que não usamos (telefone, 2FA etc.).
- O `IdentityUser` expõe `UserName { get; set; }` público, então "o username é imutável" depende de disciplina: só o cadastro o define. Nenhum endpoint de alteração deve tocar nele.
- Rota de fuga: se o perfil crescer ou o provedor de identidade mudar, os dados de perfil podem ser extraídos para uma tabela própria com uma migration.
