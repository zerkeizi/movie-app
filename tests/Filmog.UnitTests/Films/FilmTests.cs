using Filmog.Domain.Common;
using Filmog.Domain.Films;

namespace Filmog.UnitTests.Films;

public class FilmTests
{
    private const string PosterUrl = "https://image.tmdb.org/t/p/w342/poster.jpg";

    [Fact]
    public void Create_sets_all_fields_and_generates_id()
    {
        var film = Film.Create(" 348 ", "tt0078748", " Alien ", "Alien", 1979, PosterUrl);

        Assert.NotEqual(Guid.Empty, film.Id);
        Assert.Equal("348", film.CatalogId);
        Assert.Equal("tt0078748", film.ImdbId);
        Assert.Equal("Alien", film.Title);
        Assert.Equal("Alien", film.OriginalTitle);
        Assert.Equal(1979, film.ReleaseYear);
        Assert.Equal(PosterUrl, film.PosterUrl);
    }

    [Fact]
    public void Create_accepts_missing_imdb_id_year_and_poster()
    {
        var film = Film.Create("348", imdbId: "", "Alien", "Alien", releaseYear: null, posterUrl: " ");

        Assert.Null(film.ImdbId);
        Assert.Null(film.ReleaseYear);
        Assert.Null(film.PosterUrl);
    }

    [Fact]
    public void FromCatalog_copies_the_catalog_data()
    {
        var catalogFilm = new CatalogFilm(
            "348", "tt0078748", "Alien, o Oitavo Passageiro", "Alien", 1979, PosterUrl,
            Overview: "...", RuntimeMinutes: 117, Genres: ["Terror"]);

        var film = Film.FromCatalog(catalogFilm);

        Assert.Equal("348", film.CatalogId);
        Assert.Equal("tt0078748", film.ImdbId);
        Assert.Equal("Alien, o Oitavo Passageiro", film.Title);
        Assert.Equal(PosterUrl, film.PosterUrl);
    }

    public static TheoryData<string, string?, string, string, int, string> InvalidData => new()
    {
        { "", null, "Alien", "Alien", 1979, "catalogId" },
        { new string('1', Film.CatalogIdMaxLength + 1), null, "Alien", "Alien", 1979, "catalogId" },
        { "348", new string('t', Film.ImdbIdMaxLength + 1), "Alien", "Alien", 1979, "imdbId" },
        { "348", null, " ", "Alien", 1979, "title" },
        { "348", null, "Alien", "", 1979, "originalTitle" },
        { "348", null, "Alien", "Alien", 1800, "releaseYear" },
    };

    [Theory]
    [MemberData(nameof(InvalidData))]
    public void Create_rejects_invalid_data(
        string catalogId, string? imdbId, string title, string originalTitle, int releaseYear, string field)
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Film.Create(catalogId, imdbId, title, originalTitle, releaseYear, posterUrl: null));

        Assert.Equal(field, exception.Field);
    }
}
