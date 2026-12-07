using System.Net;
using System.Net.Http.Json;

namespace Filmog.IntegrationTests;

/// <summary>Atalhos de registrar e seguir, usados pelos testes de Feed e da página do filme.</summary>
public static class SocialTestHelpers
{
    public static async Task<Guid> LogAsync(HttpClient client, string catalogId, object? watchDate, decimal? rating = null)
    {
        var response = await client.PostAsJsonAsync("/diary-entries", new { catalogId, watchDate, rating });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<IdOnly>())!.Id;
    }

    public static async Task FollowAsync(HttpClient follower, string followeeName)
    {
        var response = await follower.PutAsync($"/users/{followeeName}/follow", content: null);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private sealed record IdOnly(Guid Id);
}
