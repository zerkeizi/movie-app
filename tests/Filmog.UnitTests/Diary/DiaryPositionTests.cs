using Filmog.Domain.Diary;

namespace Filmog.UnitTests.Diary;

public class DiaryPositionTests
{
    private static readonly DateOnly Today = new(2026, 12, 6);
    private static readonly DateTimeOffset Noon = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private static DiaryPosition At(int? year, int? month = null, int? day = null, int createdMinute = 0) =>
        new(WatchDate.Create(year, month, day, Today), Noon.AddMinutes(createdMinute), Guid.CreateVersion7());

    [Fact]
    public void Diary_order_puts_undated_first_and_less_precise_before_more_precise()
    {
        var undated = At(null);
        var year2015 = At(2015);
        var march2015 = At(2015, 3);
        var march1st2015 = At(2015, 3, 1);
        var march10th2015 = At(2015, 3, 10);
        var year2016 = At(2016);

        DiaryPosition[] shuffled = [year2016, march10th2015, undated, march1st2015, year2015, march2015];

        // 2015, 2015-03 e 2015-03-01 têm a mesma data de início: a precisão desempata.
        Assert.Equal(
            [undated, year2015, march2015, march1st2015, march10th2015, year2016],
            shuffled.Order().ToArray());
    }

    [Fact]
    public void Same_watch_date_is_ordered_by_creation()
    {
        var registeredFirst = At(2020, 5, 1, createdMinute: 0);
        var registeredLater = At(2020, 5, 1, createdMinute: 5);

        Assert.True(registeredFirst.CompareTo(registeredLater) < 0);
    }

    [Fact]
    public void First_watch_is_the_earliest_entry_of_each_film_in_diary_order()
    {
        var alien = Guid.NewGuid();
        var aliens = Guid.NewGuid();

        var alien2020 = At(2020);
        var alienUndated = At(null);   // "assisti antes, não sei quando": vem antes de 2020
        var aliens2019 = At(2019);

        var firstWatches = Rewatch.FirstWatchIds(
            [(alien, alien2020), (alien, alienUndated), (aliens, aliens2019)]);

        // Comparação como conjunto: Guids v7 gerados no mesmo milissegundo não têm ordem garantida
        // entre si (só o milissegundo é ordenado; o resto é aleatório).
        Assert.True(firstWatches.SetEquals([alienUndated.Id, aliens2019.Id]));
    }
}
