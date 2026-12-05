using Filmog.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Filmog.Infrastructure.Persistence;

// IdentityUserContext = as tabelas do Identity para usuários (sem roles, que não usamos no v1).
public sealed class FilmogDbContext(DbContextOptions<FilmogDbContext> options)
    : IdentityUserContext<User, Guid>(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Primeiro o Identity configura as tabelas dele; depois as configurações deste
        // assembly ajustam o que for preciso (inclusive os nomes das tabelas do Identity).
        base.OnModelCreating(modelBuilder);

        // Cada entidade tem sua própria classe IEntityTypeConfiguration<T> neste assembly,
        // mantendo o Domain livre de detalhes de persistência.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FilmogDbContext).Assembly);
    }
}
