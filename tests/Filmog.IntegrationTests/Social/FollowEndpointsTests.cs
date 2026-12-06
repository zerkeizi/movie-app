using System.Net;
using Filmog.Domain.Social;
using Filmog.Infrastructure.Identity;
using Filmog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Filmog.IntegrationTests.TestUsers;

namespace Filmog.IntegrationTests.Social;

[Collection(ApiCollection.Name)]
public class FollowEndpointsTests(FilmogApiFactory factory)
{
    [Fact]
    public async Task Put_follow_creates_the_relationship()
    {
        var (ana, anaUsername) = await CreateSignedInAsync(factory);
        var (_, biaUsername) = await CreateSignedInAsync(factory);

        var response = await ana.PutAsync($"/users/{biaUsername}/follow", content: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(await IsFollowing(anaUsername, biaUsername));
    }

    [Fact]
    public async Task Put_follow_twice_is_idempotent()
    {
        var (ana, anaUsername) = await CreateSignedInAsync(factory);
        var (_, biaUsername) = await CreateSignedInAsync(factory);

        var first = await ana.PutAsync($"/users/{biaUsername}/follow", content: null);
        var second = await ana.PutAsync($"/users/{biaUsername}/follow", content: null);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(1, await CountFollows(anaUsername, biaUsername));
    }

    [Fact]
    public async Task Following_is_one_directional()
    {
        var (ana, anaUsername) = await CreateSignedInAsync(factory);
        var (_, biaUsername) = await CreateSignedInAsync(factory);

        await ana.PutAsync($"/users/{biaUsername}/follow", content: null);

        Assert.True(await IsFollowing(anaUsername, biaUsername));
        Assert.False(await IsFollowing(biaUsername, anaUsername));
    }

    [Fact]
    public async Task Put_follow_yourself_returns_400()
    {
        var (ana, anaUsername) = await CreateSignedInAsync(factory);

        var response = await ana.PutAsync($"/users/{anaUsername}/follow", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_follow_unknown_user_returns_404()
    {
        var (ana, _) = await CreateSignedInAsync(factory);

        var response = await ana.PutAsync("/users/nobody_here_404/follow", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Put_follow_without_login_returns_401()
    {
        var (_, biaUsername) = await CreateSignedInAsync(factory);

        var response = await factory.CreateClient().PutAsync($"/users/{biaUsername}/follow", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Delete_follow_removes_the_relationship()
    {
        var (ana, anaUsername) = await CreateSignedInAsync(factory);
        var (_, biaUsername) = await CreateSignedInAsync(factory);
        await ana.PutAsync($"/users/{biaUsername}/follow", content: null);

        var response = await ana.DeleteAsync($"/users/{biaUsername}/follow");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(await IsFollowing(anaUsername, biaUsername));
    }

    [Fact]
    public async Task Delete_follow_when_not_following_is_idempotent()
    {
        var (ana, _) = await CreateSignedInAsync(factory);
        var (_, biaUsername) = await CreateSignedInAsync(factory);

        var response = await ana.DeleteAsync($"/users/{biaUsername}/follow");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Database_rejects_duplicate_follow_as_unique_violation()
    {
        // Simula a corrida que o endpoint trata: o mesmo par inserido duas vezes.
        var (_, anaUsername) = await CreateSignedInAsync(factory);
        var (_, biaUsername) = await CreateSignedInAsync(factory);
        var (anaId, biaId) = (await UserId(anaUsername), await UserId(biaUsername));

        await SaveFollow(Follow.Create(anaId, biaId, DateTimeOffset.UtcNow));
        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => SaveFollow(Follow.Create(anaId, biaId, DateTimeOffset.UtcNow)));

        Assert.True(exception.IsUniqueViolation());
    }

    // ---------- helpers (consultam o banco direto, sem passar pela API) ----------

    private async Task<Guid> UserId(string username)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<User>>().FindByNameAsync(username);
        return user!.Id;
    }

    private async Task<int> CountFollows(string followerUsername, string followeeUsername)
    {
        var (followerId, followeeId) = (await UserId(followerUsername), await UserId(followeeUsername));

        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<FilmogDbContext>().Follows
            .CountAsync(f => f.FollowerId == followerId && f.FolloweeId == followeeId);
    }

    private async Task<bool> IsFollowing(string followerUsername, string followeeUsername) =>
        await CountFollows(followerUsername, followeeUsername) == 1;

    private async Task SaveFollow(Follow follow)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<FilmogDbContext>();
        dbContext.Follows.Add(follow);
        await dbContext.SaveChangesAsync();
    }
}
