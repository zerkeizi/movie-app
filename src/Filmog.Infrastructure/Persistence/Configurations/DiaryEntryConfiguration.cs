using Filmog.Domain.Diary;
using Filmog.Domain.Films;
using Filmog.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Filmog.Infrastructure.Persistence.Configurations;

internal sealed class DiaryEntryConfiguration : IEntityTypeConfiguration<DiaryEntry>
{
    public void Configure(EntityTypeBuilder<DiaryEntry> builder)
    {
        builder.ToTable("diary_entries", table =>
            // O banco também recusa uma precisão incoerente com a data (ADR 0003).
            table.HasCheckConstraint(
                "ck_diary_entries_watch_date_precision_matches_date",
                "(watch_date_precision = 0) = (watched_on IS NULL)"));

        // Value converter: 1 value object <-> 1 coluna.
        // (O EF não chama o converter para null; o "!" só silencia o aviso do compilador.)
        builder.Property(entry => entry.Rating)
            .HasConversion(rating => rating!.HalfStars, halfStars => Rating.FromHalfStars(halfStars));

        builder.Property(entry => entry.Review)
            .HasConversion(review => review!.Text, text => Review.Create(text))
            .HasMaxLength(Review.MaxLength);

        // Complex type: 1 value object <-> N colunas, na mesma tabela.
        builder.ComplexProperty(entry => entry.WatchDate, watchDate =>
        {
            watchDate.Property(w => w.Date).HasColumnName("watched_on");
            watchDate.Property(w => w.Precision)
                .HasColumnName("watch_date_precision")
                .HasConversion<short>(); // enum -> smallint (os valores numéricos ordenam o Diary)
        });

        // Referências só por id (sem propriedades de navegação), mas com FK no banco.
        builder.HasOne<User>().WithMany().HasForeignKey(entry => entry.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Film>().WithMany().HasForeignKey(entry => entry.FilmId)
            .OnDelete(DeleteBehavior.Restrict);

        // Dois índices nas MESMAS colunas: por isso cada HasIndex recebe um nome (no modelo do EF),
        // senão o segundo HasIndex devolveria o mesmo índice do primeiro.

        // No máximo um registro sem data por usuário e filme (índice único parcial do Postgres).
        builder.HasIndex(entry => new { entry.UserId, entry.FilmId }, "UndatedEntryUnique")
            .IsUnique()
            .HasFilter("watched_on IS NULL")
            .HasDatabaseName(DatabaseConstraints.UndatedDiaryEntryUnique);

        // Índice geral: serve o Diary de um usuário (filtro por user_id, o prefixo) e o cálculo de
        // Rewatch (user_id + film_id). Também atende a FK de user_id no ON DELETE CASCADE.
        builder.HasIndex(entry => new { entry.UserId, entry.FilmId }, "UserFilm");
    }
}
