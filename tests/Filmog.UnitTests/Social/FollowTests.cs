using Filmog.Domain.Common;
using Filmog.Domain.Social;

namespace Filmog.UnitTests.Social;

public class FollowTests
{
    private static readonly Guid Ana = Guid.CreateVersion7();
    private static readonly Guid Bia = Guid.CreateVersion7();

    [Fact]
    public void Create_sets_follower_followee_and_created_at()
    {
        var now = new DateTimeOffset(2026, 12, 5, 18, 0, 0, TimeSpan.Zero);

        var follow = Follow.Create(Ana, Bia, now);

        Assert.Equal(Ana, follow.FollowerId);
        Assert.Equal(Bia, follow.FolloweeId);
        Assert.Equal(now, follow.CreatedAt);
    }

    [Fact]
    public void Create_converts_created_at_to_utc()
    {
        var brasilia = new DateTimeOffset(2026, 12, 5, 15, 0, 0, TimeSpan.FromHours(-3));

        var follow = Follow.Create(Ana, Bia, brasilia);

        Assert.Equal(TimeSpan.Zero, follow.CreatedAt.Offset);
        Assert.Equal(18, follow.CreatedAt.Hour);
    }

    [Fact]
    public void Create_rejects_following_yourself()
    {
        var exception = Assert.Throws<DomainValidationException>(() => Follow.Create(Ana, Ana, DateTimeOffset.UtcNow));

        Assert.Equal("followee", exception.Field);
    }

    [Fact]
    public void Create_rejects_empty_ids()
    {
        Assert.Throws<ArgumentException>(() => Follow.Create(Guid.Empty, Bia, DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(() => Follow.Create(Ana, Guid.Empty, DateTimeOffset.UtcNow));
    }
}
