using Filmog.Domain.Common;
using Filmog.Domain.Films;

namespace Filmog.UnitTests.Films;

public class FilmTests
{
    [Fact]
    public void Create_sets_all_fields_and_generates_id()
    {
        var film = Film.Create(348, " Alien ", "Alien", 1979, "/poster.jpg");

        Assert.NotEqual(Guid.Empty, film.Id);
        Assert.Equal(348, film.TmdbId);
        Assert.Equal("Alien", film.Title);
        Assert.Equal("Alien", film.OriginalTitle);
        Assert.Equal(1979, film.ReleaseYear);
        Assert.Equal("/poster.jpg", film.PosterPath);
    }

    [Fact]
    public void Create_accepts_missing_year_and_poster()
    {
        var film = Film.Create(348, "Alien", "Alien", releaseYear: null, posterPath: " ");

        Assert.Null(film.ReleaseYear);
        Assert.Null(film.PosterPath);
    }

    [Theory]
    [InlineData(0, "Alien", "Alien", 1979, "tmdbId")]
    [InlineData(348, " ", "Alien", 1979, "title")]
    [InlineData(348, "Alien", "", 1979, "originalTitle")]
    [InlineData(348, "Alien", "Alien", 1800, "releaseYear")]
    public void Create_rejects_invalid_data(int tmdbId, string title, string originalTitle, int releaseYear, string field)
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Film.Create(tmdbId, title, originalTitle, releaseYear, posterPath: null));

        Assert.Equal(field, exception.Field);
    }
}
