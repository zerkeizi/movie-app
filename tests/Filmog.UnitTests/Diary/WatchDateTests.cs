using Filmog.Domain.Common;
using Filmog.Domain.Diary;

namespace Filmog.UnitTests.Diary;

public class WatchDateTests
{
    private static readonly DateOnly Today = new(2026, 12, 5);

    [Fact]
    public void Create_without_parts_returns_unknown()
    {
        var watchDate = WatchDate.Create(null, null, null, Today);

        Assert.Same(WatchDate.Unknown, watchDate);
        Assert.Null(watchDate.Date);
        Assert.Equal(WatchDatePrecision.Unknown, watchDate.Precision);
    }

    [Fact]
    public void Create_with_year_normalizes_to_first_day_of_year()
    {
        var watchDate = WatchDate.Create(2015, null, null, Today);

        Assert.Equal(new DateOnly(2015, 1, 1), watchDate.Date);
        Assert.Equal(WatchDatePrecision.Year, watchDate.Precision);
        Assert.Equal(2015, watchDate.Year);
        Assert.Null(watchDate.Month);
        Assert.Null(watchDate.Day);
    }

    [Fact]
    public void Create_with_year_and_month_normalizes_to_first_day_of_month()
    {
        var watchDate = WatchDate.Create(2015, 3, null, Today);

        Assert.Equal(new DateOnly(2015, 3, 1), watchDate.Date);
        Assert.Equal(WatchDatePrecision.Month, watchDate.Precision);
        Assert.Equal(3, watchDate.Month);
        Assert.Null(watchDate.Day);
    }

    [Fact]
    public void Create_with_full_date_keeps_the_day()
    {
        var watchDate = WatchDate.Create(2015, 3, 10, Today);

        Assert.Equal(new DateOnly(2015, 3, 10), watchDate.Date);
        Assert.Equal(WatchDatePrecision.Day, watchDate.Precision);
        Assert.Equal(10, watchDate.Day);
    }

    [Theory]
    [InlineData(null, 3, null)]   // mês sem ano
    [InlineData(null, null, 10)]  // dia sem ano
    [InlineData(2015, null, 10)]  // dia sem mês
    [InlineData(2015, 13, null)]  // mês inexistente
    [InlineData(2015, 0, null)]
    [InlineData(2015, 2, 30)]     // 30 de fevereiro
    [InlineData(2015, 2, 29)]     // 2015 não é bissexto
    [InlineData(2015, 4, 0)]
    [InlineData(1869, null, null)] // antes do primeiro filme
    public void Create_rejects_invalid_combinations(int? year, int? month, int? day)
    {
        var exception = Assert.Throws<DomainValidationException>(() => WatchDate.Create(year, month, day, Today));

        Assert.Equal("watchDate", exception.Field);
    }

    [Fact]
    public void Create_accepts_february_29_on_leap_year()
    {
        Assert.Equal(new DateOnly(2024, 2, 29), WatchDate.Create(2024, 2, 29, Today).Date);
    }

    [Theory]
    [InlineData(2026, 12, 5)] // hoje
    [InlineData(2026, 12, 6)] // hoje + 1: tolerância de fuso
    [InlineData(2026, 12, null)]
    [InlineData(2026, null, null)]
    public void Create_accepts_dates_up_to_one_day_ahead(int year, int? month, int? day)
    {
        var watchDate = WatchDate.Create(year, month, day, Today);

        Assert.NotEqual(WatchDate.Unknown, watchDate);
    }

    [Theory]
    [InlineData(2026, 12, 7)]      // hoje + 2
    [InlineData(2027, 1, null)]    // mês que começa no futuro
    [InlineData(2027, null, null)] // ano que começa no futuro
    [InlineData(10000, null, null)]
    public void Create_rejects_future_dates(int year, int? month, int? day)
    {
        Assert.Throws<DomainValidationException>(() => WatchDate.Create(year, month, day, Today));
    }

    [Fact]
    public void Create_accepts_next_year_on_december_31()
    {
        // Em 31/12 (UTC), já é 1º/01 em alguns fusos: o ano seguinte é aceito.
        var newYearsEve = new DateOnly(2026, 12, 31);

        var watchDate = WatchDate.Create(2027, null, null, newYearsEve);

        Assert.Equal(new DateOnly(2027, 1, 1), watchDate.Date);
    }

    [Fact]
    public void Watch_dates_with_same_value_are_equal()
    {
        Assert.Equal(WatchDate.Create(2015, 3, null, Today), WatchDate.Create(2015, 3, null, Today));
        Assert.NotEqual(WatchDate.Create(2015, null, null, Today), WatchDate.Create(2015, 1, 1, Today));
    }
}
