using System.Net;
using System.Net.Http.Json;
using WireMock.Server;
using static Filmog.IntegrationTests.TestCatalog;
using static Filmog.IntegrationTests.TestUsers;

namespace Filmog.IntegrationTests.Users;

[Collection(ApiCollection.Name)]
public class UserEndpointsTests
{
    private readonly FilmogApiFactory _factory;
    private readonly WireMockServer _tmdb;

    public UserEndpointsTests(FilmogApiFactory factory)
    {
        _factory = factory;
        _tmdb = factory.Tmdb;
        _tmdb.Reset();
    }

    // ---------- perfil ----------

    [Fact]
    public async Task Profile_counts_distinct_films_and_films_this_year()
    {
        var (client, username) = await CreateSignedInAsync(_factory);
        var thisYear = DateTime.UtcNow.Year;
        var filmA = StubFilm(_tmdb);
        var filmB = StubFilm(_tmdb);
        var filmC = StubFilm(_tmdb);

        await LogAsync(client, filmA, new { year = 2020, month = 5, day = 1 });
        await LogAsync(client, filmA, new { year = thisYear });              // Rewatch: o filme A conta uma vez só
        await LogAsync(client, filmB, watchDate: null);                       // sem data: não conta no ano
        await LogAsync(client, filmC, new { year = thisYear, month = 1 });

        var profile = await _factory.CreateClient().GetFromJsonAsync<ProfileDto>($"/users/{username}");

        Assert.NotNull(profile);
        Assert.Equal(username, profile.Username);
        Assert.Equal("Pessoa de Teste", profile.DisplayName);
        Assert.Equal(3, profile.FilmsCount);
        Assert.Equal(2, profile.FilmsThisYearCount);
    }

    [Fact]
    public async Task Profile_counts_followers_and_following_and_tells_if_the_viewer_follows()
    {
        var (target, targetName) = await CreateSignedInAsync(_factory);
        var (viewer, _) = await CreateSignedInAsync(_factory);
        var (other, otherName) = await CreateSignedInAsync(_factory);

        await FollowAsync(viewer, targetName);
        await FollowAsync(other, targetName);
        await FollowAsync(target, otherName);

        var asViewer = await viewer.GetFromJsonAsync<ProfileDto>($"/users/{targetName}");
        var asAnonymous = await _factory.CreateClient().GetFromJsonAsync<ProfileDto>($"/users/{targetName}");
        var asSelf = await target.GetFromJsonAsync<ProfileDto>($"/users/{targetName}");

        Assert.Equal(2, asViewer!.FollowersCount);
        Assert.Equal(1, asViewer.FollowingCount);
        Assert.True(asViewer.IsFollowing);
        Assert.Null(asAnonymous!.IsFollowing);
        Assert.False(asSelf!.IsFollowing);
    }

    [Fact]
    public async Task Profile_of_unknown_user_returns_404()
    {
        var response = await _factory.CreateClient().GetAsync("/users/ninguem_aqui_xyz");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- seguidores e seguidos ----------

    [Fact]
    public async Task Followers_are_listed_most_recent_first_with_the_viewers_relation()
    {
        var (_, targetName) = await CreateSignedInAsync(_factory);
        var (first, firstName) = await CreateSignedInAsync(_factory);
        var (second, secondName) = await CreateSignedInAsync(_factory);
        var (viewer, _) = await CreateSignedInAsync(_factory);

        await FollowAsync(first, targetName);
        await FollowAsync(second, targetName);
        await FollowAsync(viewer, firstName);

        var asViewer = await GetUsersAsync(viewer, $"/users/{targetName}/followers");
        var asAnonymous = await GetUsersAsync(_factory.CreateClient(), $"/users/{targetName}/followers");

        Assert.Equal(
            [(secondName, false), (firstName, true)],
            asViewer.Items.Select(user => (user.Username, user.IsFollowing ?? false)));
        Assert.All(asAnonymous.Items, user => Assert.Null(user.IsFollowing));
    }

    [Fact]
    public async Task Following_is_listed_most_recent_first_and_paginated()
    {
        var (target, targetName) = await CreateSignedInAsync(_factory);
        var (_, firstName) = await CreateSignedInAsync(_factory);
        var (_, secondName) = await CreateSignedInAsync(_factory);

        await FollowAsync(target, firstName);
        await FollowAsync(target, secondName);

        var page1 = await GetUsersAsync(target, $"/users/{targetName}/following?pageSize=1");
        var page2 = await GetUsersAsync(target, $"/users/{targetName}/following?page=2&pageSize=1");

        Assert.Equal(2, page1.TotalItems);
        Assert.Equal([secondName], page1.Items.Select(user => user.Username));
        Assert.Equal([firstName], page2.Items.Select(user => user.Username));
        Assert.True(page1.Items[0].IsFollowing); // o próprio target segue quem está na lista dele
    }

    [Theory]
    [InlineData("followers")]
    [InlineData("following")]
    public async Task Lists_of_unknown_user_return_404(string list)
    {
        var response = await _factory.CreateClient().GetAsync($"/users/ninguem_aqui_xyz/{list}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- busca ----------

    [Fact]
    public async Task Search_matches_username_prefix_only_and_ignores_case()
    {
        // Prefixo aleatório: o banco filmog_test acumula usuários de outras execuções.
        var prefix = "s" + Guid.NewGuid().ToString("N")[..6];
        await RegisterNamedAsync($"{prefix}_a");
        await RegisterNamedAsync($"{prefix}_b");
        await RegisterNamedAsync($"{prefix}xa");   // casa com o prefixo, mas não com "{prefix}_"
        await RegisterNamedAsync($"x{prefix}");    // contém o termo, mas não começa com ele

        var byPrefix = await SearchAsync(prefix.ToUpperInvariant());
        var withUnderscore = await SearchAsync($"{prefix}_");

        Assert.Equal([$"{prefix}_a", $"{prefix}_b", $"{prefix}xa"], byPrefix.OrderBy(name => name, StringComparer.Ordinal));
        // O "_" é um curinga no LIKE do SQL; aqui ele precisa valer como o caractere "_" mesmo.
        Assert.Equal([$"{prefix}_a", $"{prefix}_b"], withUnderscore.OrderBy(name => name, StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("/users")]
    [InlineData("/users?query=%20")]
    [InlineData("/users?query=abcdefghijklmnopqrstu")] // 21 caracteres
    public async Task Search_without_a_valid_query_returns_400(string url)
    {
        var response = await _factory.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- helpers ----------

    private static async Task LogAsync(HttpClient client, string catalogId, object? watchDate)
    {
        var response = await client.PostAsJsonAsync("/diary-entries", new { catalogId, watchDate });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task FollowAsync(HttpClient follower, string followeeName)
    {
        var response = await follower.PutAsync($"/users/{followeeName}/follow", content: null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static async Task<PageDto> GetUsersAsync(HttpClient client, string url) =>
        (await client.GetFromJsonAsync<PageDto>(url))!;

    private async Task RegisterNamedAsync(string username)
    {
        var response = await RegisterAsync(_factory.CreateClient(), $"{username}@test.local", username);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private async Task<List<string>> SearchAsync(string query)
    {
        var page = await GetUsersAsync(_factory.CreateClient(), $"/users?query={Uri.EscapeDataString(query)}");
        return page.Items.Select(user => user.Username).ToList();
    }

    private sealed record ProfileDto(
        string Username, string DisplayName, int FilmsCount, int FilmsThisYearCount,
        int FollowersCount, int FollowingCount, bool? IsFollowing);

    private sealed record UserDto(string Username, string DisplayName, bool? IsFollowing);

    private sealed record PageDto(List<UserDto> Items, int Page, int PageSize, int TotalItems);
}
