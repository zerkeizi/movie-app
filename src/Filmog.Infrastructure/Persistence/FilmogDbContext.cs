using Microsoft.EntityFrameworkCore;

namespace Filmog.Infrastructure.Persistence;

public sealed class FilmogDbContext(DbContextOptions<FilmogDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Cada entidade terá sua própria classe IEntityTypeConfiguration<T> neste assembly,
        // mantendo o Domain livre de detalhes de persistência.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FilmogDbContext).Assembly);
    }
}
