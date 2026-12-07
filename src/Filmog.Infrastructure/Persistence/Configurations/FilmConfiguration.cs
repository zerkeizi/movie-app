using Filmog.Domain.Films;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Filmog.Infrastructure.Persistence.Configurations;

internal sealed class FilmConfiguration : IEntityTypeConfiguration<Film>
{
    public void Configure(EntityTypeBuilder<Film> builder)
    {
        builder.ToTable("films");

        builder.Property(film => film.CatalogId).HasMaxLength(Film.CatalogIdMaxLength);
        builder.Property(film => film.ImdbId).HasMaxLength(Film.ImdbIdMaxLength);

        builder.HasIndex(film => film.CatalogId).IsUnique().HasDatabaseName(DatabaseConstraints.FilmCatalogIdUnique);
    }
}
