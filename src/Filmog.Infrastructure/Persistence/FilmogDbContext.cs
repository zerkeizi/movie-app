using Filmog.Domain.Diary;
using Filmog.Domain.Films;
using Filmog.Domain.Social;
using Filmog.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Filmog.Infrastructure.Persistence;

// IdentityUserContext = as tabelas do Identity para usuários (sem roles, que não usamos no v1).
public sealed class FilmogDbContext(DbContextOptions<FilmogDbContext> options)
    : IdentityUserContext<User, Guid>(options)
{
    public DbSet<Film> Films => Set<Film>();
    public DbSet<DiaryEntry> DiaryEntries => Set<DiaryEntry>();
    public DbSet<Follow> Follows => Set<Follow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Primeiro o Identity configura as tabelas dele; depois as configurações deste
        // assembly ajustam o que for preciso (inclusive os nomes das tabelas do Identity).
        base.OnModelCreating(modelBuilder);

        // Renomeada aqui (e não na UserConfiguration) para valer antes de qualquer configuração
        // que crie FKs para "users": a convenção snake_case calcula o nome da FK no momento em que
        // ela é criada, e as configurações são aplicadas em ordem alfabética.
        modelBuilder.Entity<User>().ToTable("users");

        // Cada entidade tem sua própria classe IEntityTypeConfiguration<T> neste assembly,
        // mantendo o Domain livre de detalhes de persistência.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FilmogDbContext).Assembly);
    }
}
