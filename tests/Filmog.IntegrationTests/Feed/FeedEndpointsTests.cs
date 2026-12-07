using System.Net;
using System.Net.Http.Json;
using WireMock.Server;
using static Filmog.IntegrationTests.SocialTestHelpers;
using static Filmog.IntegrationTests.TestCatalog;
using static Filmog.IntegrationTests.TestUsers;

namespace Filmog.IntegrationTests.Feed;

[Collection(ApiCollection.Name)]
public class FeedEndpointsTests
{
    private readonly FilmogApiFactory _factory;
    private readonly WireMockServer _tmdb;

    public FeedEndpointsTests(FilmogApiFactory factory)
    {
        _factory = factory;
        _tmdb = factory.Tmdb;
        _tmdb.Reset();
    }

    [Fact]
    public async Task Feed_shows_entries_of_followed_users_in_creation_order()
    {
        var (viewer, _) = await CreateSignedInAsync(_factory);
        var (ana, anaName) = await CreateSignedInAsync(_factory);
        var (bia, biaName) = await CreateSignedInAsync(_factory);
        var (stranger, _) = await CreateSignedInAsync(_factory);
        await FollowAsync(viewer, anaName);
        await FollowAsync(viewer, biaName);

        var anaEntry = await LogAsync(ana, StubFilm(_tmdb), new { year = 2024 });
        // Assistido há muito tempo, mas registrado DEPOIS: no Feed vem primeiro (a ordem é a de criação).
        var biaEntry = await LogAsync(bia, StubFilm(_tmdb), new { year = 2010 });
        await LogAsync(stranger, StubFilm(_tmdb), new { year = 2025 }); // não sigo
        await LogAsync(viewer, StubFilm(_tmdb), new { year = 2025 });   // meu: não entra no meu Feed

        var feed = await GetFeedAsync(viewer);

        Assert.Equal([biaEntry, anaEntry], feed.Items.Select(entry => entry.Id));
        Assert.Equal([biaName, anaName], feed.Items.Select(entry => entry.Username));
        Assert.All(feed.Items, entry => Assert.Equal("Pessoa de Teste", entry.DisplayName));
    }

    [Fact]
    public async Task Feed_marks_rewatches_by_diary_order_not_by_creation()
    {
        var (viewer, _) = await CreateSignedInAsync(_factory);
        var (ana, anaName) = await CreateSignedInAsync(_factory);
        await FollowAsync(viewer, anaName);
        var catalogId = StubFilm(_tmdb);

        var watched2020 = await LogAsync(ana, catalogId, new { year = 2020 });
        var watched2019 = await LogAsync(ana, catalogId, new { year = 2019 }); // registrado depois, assistido antes

        var isRewatch = (await GetFeedAsync(viewer)).Items.ToDictionary(entry => entry.Id, entry => entry.IsRewatch);

        Assert.True(isRewatch[watched2020]);
        Assert.False(isRewatch[watched2019]);
    }

    [Fact]
    public async Task Feed_is_paginated_and_unfollowing_removes_entries()
    {
        var (viewer, _) = await CreateSignedInAsync(_factory);
        var (ana, anaName) = await CreateSignedInAsync(_factory);
        var (bia, biaName) = await CreateSignedInAsync(_factory);
        await FollowAsync(viewer, anaName);
        await FollowAsync(viewer, biaName);
        await LogAsync(ana, StubFilm(_tmdb), new { year = 2020 });
        await LogAsync(ana, StubFilm(_tmdb), new { year = 2021 });
        await LogAsync(bia, StubFilm(_tmdb), new { year = 2022 });

        var page2 = await GetFeedAsync(viewer, "?page=2&pageSize=2");
        Assert.Equal(3, page2.TotalItems);
        Assert.Single(page2.Items);

        await viewer.DeleteAsync($"/users/{biaName}/follow");
        var afterUnfollow = await GetFeedAsync(viewer);

        Assert.Equal(2, afterUnfollow.TotalItems);
        Assert.All(afterUnfollow.Items, entry => Assert.Equal(anaName, entry.Username));
    }

    [Fact]
    public async Task Feed_requires_login()
    {
        var response = await _factory.CreateClient().GetAsync("/feed");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<PageDto> GetFeedAsync(HttpClient client, string query = "") =>
        (await client.GetFromJsonAsync<PageDto>($"/feed{query}"))!;

    private sealed record EntryDto(Guid Id, string Username, string DisplayName, bool IsRewatch);

    private sealed record PageDto(List<EntryDto> Items, int Page, int PageSize, int TotalItems);
}
