using System.Net;
using System.Net.Http.Json;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using static Filmog.IntegrationTests.TestCatalog;
using static Filmog.IntegrationTests.TestUsers;

namespace Filmog.IntegrationTests.Diary;

[Collection(ApiCollection.Name)]
public class DiaryEntryEndpointsTests
{
    private readonly FilmogApiFactory _factory;
    private readonly WireMockServer _tmdb;

    public DiaryEntryEndpointsTests(FilmogApiFactory factory)
    {
        _factory = factory;
        _tmdb = factory.Tmdb;
        _tmdb.Reset();
    }

    // ---------- criar ----------

    [Fact]
    public async Task Create_registers_entry_with_film_from_catalog()
    {
        var (client, username) = await CreateSignedInAsync(_factory);
        var catalogId = StubFilm(_tmdb, "Alien, o Oitavo Passageiro");

        var response = await client.PostAsJsonAsync("/diary-entries", new
        {
            catalogId,
            watchDate = new { year = 2024, month = 5 },
            rating = 4.5,
            review = "  Ainda assusta.  ",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var entry = await response.Content.ReadFromJsonAsync<EntryDto>();
        Assert.NotNull(entry);
        Assert.Equal($"/diary-entries/{entry.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(username, entry.Username);
        Assert.Equal(catalogId, entry.Film.CatalogId);
        Assert.Equal("Alien, o Oitavo Passageiro", entry.Film.Title);
        Assert.Equal("https://image.tmdb.org/t/p/w342/poster.jpg", entry.Film.PosterUrl);
        Assert.Equal(new WatchDateDto(2024, 5, null), entry.WatchDate);
        Assert.Equal(4.5m, entry.Rating);
        Assert.Equal("Ainda assusta.", entry.Review);
        Assert.False(entry.IsRewatch);
    }

    [Fact]
    public async Task Second_entry_for_the_same_film_reuses_the_local_film()
    {
        var (client, _) = await CreateSignedInAsync(_factory);
        var catalogId = StubFilm(_tmdb);

        await PostEntryAsync(client, catalogId, new { year = 2020 });
        var second = await PostEntryAsync(client, catalogId, new { year = 2021 });

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Single(_tmdb.LogEntries); // só o 1º registro consultou o Catalog
    }

    [Fact]
    public async Task Create_with_film_unknown_to_the_catalog_returns_400()
    {
        var (client, _) = await CreateSignedInAsync(_factory);
        var catalogId = NewCatalogId();
        _tmdb.Given(Request.Create().WithPath($"/movie/{catalogId}").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(404));

        var response = await PostEntryAsync(client, catalogId, watchDate: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDto>();
        Assert.Contains("catalogId", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Create_returns_503_when_the_catalog_is_down()
    {
        var (client, _) = await CreateSignedInAsync(_factory);
        _tmdb.Given(Request.Create().WithPath("/movie/*").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(500));

        var response = await PostEntryAsync(client, NewCatalogId(), watchDate: null);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Create_requires_login()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/diary-entries", new { catalogId = "348" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public static TheoryData<object> InvalidDetails => new()
    {
        new { watchDate = new { year = 2100 } },          // futuro
        new { watchDate = new { year = 2020, day = 3 } }, // dia sem mês
        new { rating = 3.3 },                             // fora dos passos de meia estrela
        new { review = new string('a', 2001) },
    };

    [Theory]
    [MemberData(nameof(InvalidDetails))]
    public async Task Create_with_invalid_details_returns_400_without_calling_the_catalog(object details)
    {
        var (client, _) = await CreateSignedInAsync(_factory);

        // Junta { catalogId } com os detalhes inválidos num JSON só.
        var body = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(details))!.AsObject();
        body["catalogId"] = NewCatalogId();

        var response = await client.PostAsJsonAsync("/diary-entries", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_tmdb.LogEntries);
    }

    [Fact]
    public async Task Second_undated_entry_for_the_same_film_returns_409()
    {
        var (client, _) = await CreateSignedInAsync(_factory);
        var catalogId = StubFilm(_tmdb);
        await PostEntryAsync(client, catalogId, watchDate: null);

        var response = await PostEntryAsync(client, catalogId, watchDate: null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ---------- editar e excluir ----------

    [Fact]
    public async Task Owner_can_update_and_null_clears_the_rating()
    {
        var (client, _) = await CreateSignedInAsync(_factory);
        var created = await CreateEntryAsync(client, StubFilm(_tmdb), new { year = 2020 }, rating: 3);

        var response = await client.PutAsJsonAsync($"/diary-entries/{created.Id}", new
        {
            watchDate = new { year = 2020, month = 7, day = 14 },
            rating = (decimal?)null,
            review = "Melhor do que eu lembrava.",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<EntryDto>();
        Assert.Equal(new WatchDateDto(2020, 7, 14), updated!.WatchDate);
        Assert.Null(updated.Rating);
        Assert.Equal("Melhor do que eu lembrava.", updated.Review);
    }

    [Fact]
    public async Task Update_requires_every_field()
    {
        var (client, _) = await CreateSignedInAsync(_factory);
        var created = await CreateEntryAsync(client, StubFilm(_tmdb), new { year = 2020 });

        // PUT substitui o registro inteiro: "review" ausente é erro, e não "não mexa na review".
        var response = await client.PutAsJsonAsync($"/diary-entries/{created.Id}", new
        {
            watchDate = new { year = 2020 },
            rating = 4,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_to_undated_returns_409_when_another_undated_entry_exists()
    {
        var (client, _) = await CreateSignedInAsync(_factory);
        var catalogId = StubFilm(_tmdb);
        await PostEntryAsync(client, catalogId, watchDate: null);
        var dated = await CreateEntryAsync(client, catalogId, new { year = 2020 });

        var response = await client.PutAsJsonAsync($"/diary-entries/{dated.Id}",
            new { watchDate = (object?)null, rating = (decimal?)null, review = (string?)null });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Others_cannot_update_or_delete_an_entry()
    {
        var (owner, _) = await CreateSignedInAsync(_factory);
        var (intruder, _) = await CreateSignedInAsync(_factory);
        var created = await CreateEntryAsync(owner, StubFilm(_tmdb), new { year = 2020 });

        var update = await intruder.PutAsJsonAsync($"/diary-entries/{created.Id}",
            new { watchDate = (object?)null, rating = 5, review = "hackeado" });
        var delete = await intruder.DeleteAsync($"/diary-entries/{created.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task Delete_removes_the_entry()
    {
        var (client, _) = await CreateSignedInAsync(_factory);
        var created = await CreateEntryAsync(client, StubFilm(_tmdb), new { year = 2020 });

        var delete = await client.DeleteAsync($"/diary-entries/{created.Id}");
        var get = await client.GetAsync($"/diary-entries/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    // ---------- Diary ----------

    [Fact]
    public async Task Diary_lists_most_recent_first_with_undated_last()
    {
        var (client, username) = await CreateSignedInAsync(_factory);

        // Filmes diferentes, para nenhum ser Rewatch; registrados fora de ordem de propósito.
        await CreateEntryAsync(client, StubFilm(_tmdb, "Ano"), new { year = 2015 });
        await CreateEntryAsync(client, StubFilm(_tmdb, "Sem data"), watchDate: null);
        await CreateEntryAsync(client, StubFilm(_tmdb, "Dia"), new { year = 2015, month = 3, day = 10 });
        await CreateEntryAsync(client, StubFilm(_tmdb, "Recente"), new { year = 2020, month = 1, day = 2 });
        await CreateEntryAsync(client, StubFilm(_tmdb, "Mês"), new { year = 2015, month = 3 });

        var diary = await GetDiaryAsync(client, username);

        Assert.Equal(["Recente", "Dia", "Mês", "Ano", "Sem data"], diary.Items.Select(entry => entry.Film.Title));
    }

    [Fact]
    public async Task Rewatch_is_recalculated_when_an_earlier_watch_is_added_later()
    {
        var (client, username) = await CreateSignedInAsync(_factory);
        var catalogId = StubFilm(_tmdb);

        var watched2020 = await CreateEntryAsync(client, catalogId, new { year = 2020, month = 5, day = 1 });
        Assert.False(watched2020.IsRewatch);

        // "Ah, eu já tinha visto em 2019": o de 2020 passa a ser Rewatch.
        var watched2019 = await CreateEntryAsync(client, catalogId, new { year = 2019 });
        // "E antes disso, nem sei quando": sem data vem primeiro no Diary.
        var undated = await CreateEntryAsync(client, catalogId, watchDate: null);

        var diary = await GetDiaryAsync(client, username);
        var isRewatch = diary.Items.ToDictionary(entry => entry.Id, entry => entry.IsRewatch);

        Assert.True(isRewatch[watched2020.Id]);
        Assert.True(isRewatch[watched2019.Id]);
        Assert.False(isRewatch[undated.Id]);
    }

    [Fact]
    public async Task Diary_is_paginated()
    {
        var (client, username) = await CreateSignedInAsync(_factory);
        var catalogId = StubFilm(_tmdb);
        foreach (var year in new[] { 2018, 2019, 2020 })
        {
            await CreateEntryAsync(client, catalogId, new { year });
        }

        var page1 = await GetDiaryAsync(client, username, "?pageSize=2");
        var page2 = await GetDiaryAsync(client, username, "?page=2&pageSize=2");

        Assert.Equal(3, page1.TotalItems);
        Assert.Equal([2020, 2019], page1.Items.Select(entry => entry.WatchDate.Year));
        Assert.Equal([2018], page2.Items.Select(entry => entry.WatchDate.Year));
    }

    [Fact]
    public async Task Diary_of_unknown_user_returns_404()
    {
        var response = await _factory.CreateClient().GetAsync("/users/ninguem_aqui_xyz/diary");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?pageSize=101")]
    public async Task Diary_with_invalid_paging_returns_400(string query)
    {
        var (client, username) = await CreateSignedInAsync(_factory);

        var response = await client.GetAsync($"/users/{username}/diary{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- helpers ----------

    private static Task<HttpResponseMessage> PostEntryAsync(
        HttpClient client, string catalogId, object? watchDate, decimal? rating = null) =>
        client.PostAsJsonAsync("/diary-entries", new { catalogId, watchDate, rating });

    private static async Task<EntryDto> CreateEntryAsync(
        HttpClient client, string catalogId, object? watchDate, decimal? rating = null)
    {
        var response = await PostEntryAsync(client, catalogId, watchDate, rating);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<EntryDto>())!;
    }

    private static async Task<PageDto> GetDiaryAsync(HttpClient client, string username, string query = "") =>
        (await client.GetFromJsonAsync<PageDto>($"/users/{username}/diary{query}"))!;

    private sealed record WatchDateDto(int? Year, int? Month, int? Day);

    private sealed record FilmDto(string CatalogId, string Title, int? ReleaseYear, string? PosterUrl);

    private sealed record EntryDto(
        Guid Id, string Username, FilmDto Film, WatchDateDto WatchDate,
        decimal? Rating, string? Review, bool IsRewatch, DateTimeOffset CreatedAt);

    private sealed record PageDto(List<EntryDto> Items, int Page, int PageSize, int TotalItems);

    private sealed record ValidationProblemDto(Dictionary<string, string[]> Errors);
}
