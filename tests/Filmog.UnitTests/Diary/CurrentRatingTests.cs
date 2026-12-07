using Filmog.Domain.Diary;

namespace Filmog.UnitTests.Diary;

public class CurrentRatingTests
{
    private static readonly DateOnly Today = new(2026, 12, 7);
    private static readonly DateTimeOffset Noon = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    private static (DiaryPosition, Rating?) Entry(int? year, decimal? stars, int createdMinute = 0) =>
        (new DiaryPosition(WatchDate.Create(year, null, null, Today), Noon.AddMinutes(createdMinute), Guid.CreateVersion7()),
         stars is null ? null : Rating.FromStars(stars.Value));

    [Fact]
    public void Is_the_rating_of_the_latest_entry_in_diary_order()
    {
        // Registrado por último, mas assistido antes: não é o "mais recente" do Diary.
        var rating = CurrentRating.Of([Entry(2024, 4.5m, createdMinute: 0), Entry(2020, 2m, createdMinute: 5)]);

        Assert.Equal(Rating.FromStars(4.5m), rating);
    }

    [Fact]
    public void Ignores_later_entries_without_rating()
    {
        var rating = CurrentRating.Of([Entry(2020, 3m), Entry(2024, stars: null)]);

        Assert.Equal(Rating.FromStars(3m), rating);
    }

    [Fact]
    public void Undated_entry_comes_before_any_dated_one()
    {
        var rating = CurrentRating.Of([Entry(2020, 3.5m), Entry(null, 1m, createdMinute: 5)]);

        Assert.Equal(Rating.FromStars(3.5m), rating);
    }

    [Fact]
    public void Is_null_when_no_entry_has_a_rating()
    {
        Assert.Null(CurrentRating.Of([Entry(2020, stars: null)]));
        Assert.Null(CurrentRating.Of([]));
    }
}
