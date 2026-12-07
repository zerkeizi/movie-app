using System.Net;
using System.Net.Http.Json;
using WireMock.Server;
using static Filmog.IntegrationTests.SocialTestHelpers;
using static Filmog.IntegrationTests.TestCatalog;
using static Filmog.IntegrationTests.TestUsers;

namespace Filmog.IntegrationTests.Films;

/// <summary>Os dados do Filmog na página do filme: meus registros e quem eu sigo assistiu.</summary>
[Collection(ApiCollection.Name)]
public class FilmSocialEndpointsTests
{
    private readonly FilmogApiFactory _factory;
    private readonly WireMockServer _tmdb;

    public FilmSocialEndpointsTests(FilmogApiFactory factory)
    {
        _factory = factory;
        _tmdb = factory.Tmdb;
        _tmdb.Reset();
    }

    // ---------- meus registros ----------

    [Fact]
    public async Task My_entries_come_in_display_order_with_the_current_rating()
    {
        var (me, _) = await CreateSignedInAsync(_factory);
        var (other, _) = await CreateSignedInAsync(_factory);
        var catalogId = StubFilm(_tmdb);

        var watched2020 = await LogAsync(me, catalogId, new { year = 2020 }, rating: 4);
        var watched2023 = await LogAsync(me, catalogId, new { year = 2023 });            // mais recente, sem nota
        var watched2018 = await LogAsync(me, catalogId, new { year = 2018 }, rating: 2); // registrado por último
        await LogAsync(other, catalogId, new { year = 2024 }, rating: 5);                // de outra pessoa

        var mine = await GetMyEntriesAsync(me, catalogId);

        Assert.Equal([watched2023, watched2020, watched2018], mine.Entries.Select(entry => entry.Id));
        // A nota do mais recente NA ORDEM DO DIARY que tem nota (2020), e não a do último registrado (2018).
        Assert.Equal(4m, mine.CurrentRating);
        // 2018 é a primeira vez na ordem do Diary; as outras duas são Rewatch.
        Assert.Equal([true, true, false], mine.Entries.Select(entry => entry.IsRewatch));
    }

    [Fact]
    public async Task My_entries_are_empty_for_a_film_i_never_logged()
    {
        var (me, _) = await CreateSignedInAsync(_factory);
        var (other, _) = await CreateSignedInAsync(_factory);
        var loggedByOther = StubFilm(_tmdb);
        await LogAsync(other, loggedByOther, new { year = 2020 }, rating: 5);

        _tmdb.Reset(); // a partir daqui, nenhuma chamada ao Catalog é esperada

        var neverLogged = await GetMyEntriesAsync(me, loggedByOther);
        var unknownToFilmog = await GetMyEntriesAsync(me, NewCatalogId()); // ninguém registrou: nem existe no banco

        Assert.Null(neverLogged.CurrentRating);
        Assert.Empty(neverLogged.Entries);
        Assert.Null(unknownToFilmog.CurrentRating);
        Assert.Empty(unknownToFilmog.Entries);
        Assert.Empty(_tmdb.LogEntries); // os dados do Filmog não dependem da TMDB
    }

    // ---------- quem eu sigo assistiu ----------

    [Fact]
    public async Task Following_watched_lists_each_followed_user_once_by_latest_entry()
    {
        var (me, _) = await CreateSignedInAsync(_factory);
        var (ana, anaName) = await CreateSignedInAsync(_factory);
        var (bia, biaName) = await CreateSignedInAsync(_factory);
        var (stranger, _) = await CreateSignedInAsync(_factory);
        await FollowAsync(me, anaName);
        await FollowAsync(me, biaName);
        var catalogId = StubFilm(_tmdb);

        await LogAsync(ana, catalogId, new { year = 2019 });
        await LogAsync(bia, catalogId, new { year = 2020 });
        await LogAsync(ana, catalogId, new { year = 2021 }); // Rewatch da Ana: ela é a mais recente
        await LogAsync(stranger, catalogId, new { year = 2022 }); // não sigo
        await LogAsync(me, catalogId, new { year = 2023 });       // eu mesmo não entro

        var watched = await GetFollowingWatchedAsync(me, catalogId);

        Assert.Equal(2, watched.TotalItems);
        Assert.Equal([anaName, biaName], watched.Items.Select(user => user.Username));
        Assert.All(watched.Items, user => Assert.True(user.IsFollowing));
    }

    [Fact]
    public async Task Following_watched_is_empty_for_a_film_nobody_logged()
    {
        var (me, _) = await CreateSignedInAsync(_factory);

        var watched = await GetFollowingWatchedAsync(me, NewCatalogId());

        Assert.Equal(0, watched.TotalItems);
        Assert.Empty(watched.Items);
    }

    [Theory]
    [InlineData("my-entries")]
    [InlineData("following-watched")]
    public async Task Film_social_endpoints_require_login(string endpoint)
    {
        var response = await _factory.CreateClient().GetAsync($"/films/348/{endpoint}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- helpers ----------

    private static async Task<MyEntriesDto> GetMyEntriesAsync(HttpClient client, string catalogId) =>
        (await client.GetFromJsonAsync<MyEntriesDto>($"/films/{catalogId}/my-entries"))!;

    private static async Task<UserPageDto> GetFollowingWatchedAsync(HttpClient client, string catalogId) =>
        (await client.GetFromJsonAsync<UserPageDto>($"/films/{catalogId}/following-watched"))!;

    private sealed record EntryDto(Guid Id, bool IsRewatch);

    private sealed record MyEntriesDto(decimal? CurrentRating, List<EntryDto> Entries);

    private sealed record UserDto(string Username, string DisplayName, bool? IsFollowing);

    private sealed record UserPageDto(List<UserDto> Items, int Page, int PageSize, int TotalItems);
}
