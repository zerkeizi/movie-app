namespace Filmog.Api.Users;

/// <param name="IsFollowing">Se quem está vendo segue este usuário; null para visitante anônimo.</param>
public sealed record UserProfileResponse(
    string Username,
    string DisplayName,
    int FilmsCount,
    int FilmsThisYearCount,
    int FollowersCount,
    int FollowingCount,
    bool? IsFollowing);

/// <param name="IsFollowing">Se quem está vendo segue este usuário; null para visitante anônimo.</param>
public sealed record UserSummaryResponse(string Username, string DisplayName, bool? IsFollowing);
