namespace Filmog.Domain.Diary;

/// <summary>
/// Uma vez em que um usuário assistiu a um filme. Referencia o usuário e o filme só pelos ids:
/// cada um é carregado e salvo de forma independente (aggregates separados).
/// </summary>
public sealed class DiaryEntry
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid FilmId { get; private set; }
    public WatchDate WatchDate { get; private set; } = null!; // preenchido pelo Create ou pelo EF
    public Rating? Rating { get; private set; }
    public Review? Review { get; private set; }

    /// <summary>Quando o registro foi criado (ordena o Feed). Sempre em UTC.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Onde este registro fica na ordem do Diary.</summary>
    public DiaryPosition Position => new(WatchDate, CreatedAt, Id);

    // Usado pelo EF Core ao carregar do banco.
    private DiaryEntry() { }

    /// <param name="createdAt">O instante atual, recebido como parâmetro para que o Domain não dependa do relógio.</param>
    public static DiaryEntry Create(
        Guid userId, Guid filmId, WatchDate watchDate, Rating? rating, Review? review, DateTimeOffset createdAt)
    {
        // Ids vazios não são erro do usuário, e sim um bug de quem chamou: ArgumentException, não 400.
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("O id do usuário é obrigatório.", nameof(userId));
        }

        if (filmId == Guid.Empty)
        {
            throw new ArgumentException("O id do filme é obrigatório.", nameof(filmId));
        }

        ArgumentNullException.ThrowIfNull(watchDate);

        return new DiaryEntry
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            FilmId = filmId,
            WatchDate = watchDate,
            Rating = rating,
            Review = review,
            CreatedAt = createdAt.ToUniversalTime(),
        };
    }

    /// <summary>Altera o que o dono pode alterar. O filme não pode ser trocado.</summary>
    public void Edit(WatchDate watchDate, Rating? rating, Review? review)
    {
        ArgumentNullException.ThrowIfNull(watchDate);

        WatchDate = watchDate;
        Rating = rating;
        Review = review;
    }
}
