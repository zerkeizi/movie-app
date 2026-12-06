using Filmog.Domain.Diary;
using Filmog.Domain.Films;
using Filmog.Domain.Users;
using Filmog.Infrastructure.Identity;
using Filmog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Filmog.IntegrationTests.Persistence;

/// <summary>
/// Testa o mapeamento do EF e as restrições do banco usando o DbContext direto, sem passar pela API.
/// </summary>
[Collection(ApiCollection.Name)]
public class DiaryEntryPersistenceTests(FilmogApiFactory factory)
{
    private static readonly DateOnly Today = new(2026, 12, 5);

    public static TheoryData<WatchDate> AllPrecisions =>
    [
        WatchDate.Unknown,
        WatchDate.Create(2015, null, null, Today),
        WatchDate.Create(2015, 3, null, Today),
        WatchDate.Create(2015, 3, 10, Today),
    ];

    [Theory]
    [MemberData(nameof(AllPrecisions))]
    public async Task Diary_entry_round_trips_through_the_database(WatchDate watchDate)
    {
        var (userId, filmId) = await SeedUserAndFilm();
        var entry = DiaryEntry.Create(
            userId, filmId, watchDate, Rating.FromStars(4.5m), Review.Create("Obra-prima."), DateTimeOffset.UtcNow);
        await Save(entry);

        // Um DbContext novo: garante que o dado veio do banco, e não da memória do anterior.
        await using var scope = factory.Services.CreateAsyncScope();
        var loaded = await scope.ServiceProvider.GetRequiredService<FilmogDbContext>()
            .DiaryEntries.AsNoTracking().SingleAsync(e => e.Id == entry.Id);

        // Records comparam por valor: os value objects reconstruídos são "iguais" aos originais.
        Assert.Equal(entry.WatchDate, loaded.WatchDate);
        Assert.Equal(entry.Rating, loaded.Rating);
        Assert.Equal(entry.Review, loaded.Review);
        Assert.Equal(entry.UserId, loaded.UserId);
        Assert.Equal(entry.FilmId, loaded.FilmId);
        // O Postgres guarda microssegundos; o .NET tem precisão de 100ns.
        Assert.Equal(entry.CreatedAt, loaded.CreatedAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task Second_undated_entry_for_same_user_and_film_is_rejected()
    {
        var (userId, filmId) = await SeedUserAndFilm();
        await Save(DiaryEntry.Create(userId, filmId, WatchDate.Unknown, null, null, DateTimeOffset.UtcNow));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => Save(DiaryEntry.Create(userId, filmId, WatchDate.Unknown, null, null, DateTimeOffset.UtcNow)));

        var postgres = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);
        Assert.Equal("ix_diary_entries_user_id_film_id_undated", postgres.ConstraintName);
    }

    [Fact]
    public async Task Two_entries_on_the_same_day_are_allowed()
    {
        var (userId, filmId) = await SeedUserAndFilm();
        var sameDay = WatchDate.Create(2026, 12, 5, Today);

        await Save(DiaryEntry.Create(userId, filmId, sameDay, null, null, DateTimeOffset.UtcNow));
        await Save(DiaryEntry.Create(userId, filmId, sameDay, null, null, DateTimeOffset.UtcNow));
    }

    [Fact]
    public async Task Undated_entries_for_different_films_are_allowed()
    {
        var (userId, filmId) = await SeedUserAndFilm();
        var otherFilm = Film.Create(NewCatalogId(), null, "Aliens", "Aliens", 1986, null);
        await Save(otherFilm);

        await Save(DiaryEntry.Create(userId, filmId, WatchDate.Unknown, null, null, DateTimeOffset.UtcNow));
        await Save(DiaryEntry.Create(userId, otherFilm.Id, WatchDate.Unknown, null, null, DateTimeOffset.UtcNow));
    }

    [Fact]
    public async Task Film_catalog_id_is_unique()
    {
        var catalogId = NewCatalogId();
        await Save(Film.Create(catalogId, null, "Alien", "Alien", 1979, null));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => Save(Film.Create(catalogId, null, "Alien (cópia)", "Alien", 1979, null)));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(exception.InnerException).SqlState);
    }

    // ---------- helpers ----------

    // Aleatório porque o banco filmog_test guarda os dados entre execuções e catalog_id é único.
    private static string NewCatalogId() => Guid.NewGuid().ToString("N");

    private async Task<(Guid UserId, Guid FilmId)> SeedUserAndFilm()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var user = new User(Username.Create($"u_{suffix}"), DisplayName.Create("Pessoa de Teste"), $"{suffix}@test.local");
        var result = await userManager.CreateAsync(user);
        Assert.True(result.Succeeded);

        var film = Film.Create(NewCatalogId(), "tt0078748", "Alien", "Alien", 1979, "https://image.tmdb.org/t/p/w342/poster.jpg");
        await Save(film);

        return (user.Id, film.Id);
    }

    // Cada Save usa um DbContext próprio, como aconteceria em requisições HTTP diferentes.
    private async Task Save(object entity)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FilmogDbContext>();
        dbContext.Add(entity);
        await dbContext.SaveChangesAsync();
    }
}
