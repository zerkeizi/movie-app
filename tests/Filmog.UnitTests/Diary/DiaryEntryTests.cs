using Filmog.Domain.Diary;

namespace Filmog.UnitTests.Diary;

public class DiaryEntryTests
{
    private static readonly DateOnly Today = new(2026, 12, 5);
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid FilmId = Guid.CreateVersion7();

    [Fact]
    public void Create_sets_all_fields_and_generates_id()
    {
        var watchDate = WatchDate.Create(2015, 3, 10, Today);
        var rating = Rating.FromStars(4.5m);
        var review = Review.Create("Obra-prima.");
        var now = new DateTimeOffset(2026, 12, 5, 18, 0, 0, TimeSpan.Zero);

        var entry = DiaryEntry.Create(UserId, FilmId, watchDate, rating, review, now);

        Assert.NotEqual(Guid.Empty, entry.Id);
        Assert.Equal(UserId, entry.UserId);
        Assert.Equal(FilmId, entry.FilmId);
        Assert.Equal(watchDate, entry.WatchDate);
        Assert.Equal(rating, entry.Rating);
        Assert.Equal(review, entry.Review);
        Assert.Equal(now, entry.CreatedAt);
    }

    [Fact]
    public void Create_accepts_entry_without_rating_and_review()
    {
        var entry = DiaryEntry.Create(UserId, FilmId, WatchDate.Unknown, rating: null, review: null, DateTimeOffset.UtcNow);

        Assert.Null(entry.Rating);
        Assert.Null(entry.Review);
        Assert.Equal(WatchDate.Unknown, entry.WatchDate);
    }

    [Fact]
    public void Create_converts_created_at_to_utc()
    {
        // 15h em Brasília (UTC-3) = 18h UTC.
        var brasilia = new DateTimeOffset(2026, 12, 5, 15, 0, 0, TimeSpan.FromHours(-3));

        var entry = DiaryEntry.Create(UserId, FilmId, WatchDate.Unknown, null, null, brasilia);

        Assert.Equal(TimeSpan.Zero, entry.CreatedAt.Offset);
        Assert.Equal(18, entry.CreatedAt.Hour);
    }

    [Fact]
    public void Create_rejects_empty_ids()
    {
        Assert.Throws<ArgumentException>(
            () => DiaryEntry.Create(Guid.Empty, FilmId, WatchDate.Unknown, null, null, DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(
            () => DiaryEntry.Create(UserId, Guid.Empty, WatchDate.Unknown, null, null, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Edit_changes_date_rating_and_review_but_not_the_film()
    {
        var entry = DiaryEntry.Create(UserId, FilmId, WatchDate.Unknown, null, null, DateTimeOffset.UtcNow);
        var newDate = WatchDate.Create(2020, null, null, Today);

        entry.Edit(newDate, Rating.FromStars(3m), Review.Create("Melhor na segunda vez."));

        Assert.Equal(newDate, entry.WatchDate);
        Assert.Equal(6, entry.Rating!.HalfStars);
        Assert.Equal("Melhor na segunda vez.", entry.Review!.Text);
        Assert.Equal(FilmId, entry.FilmId);
    }
}
