using System.Security.Claims;
using Filmog.Api.Auth;
using Filmog.Api.Common;
using Filmog.Api.Diary;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Filmog.Api.Feed;

public static class FeedEndpoints
{
    public static IEndpointRouteBuilder MapFeedEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/feed", GetFeed).WithTags("Feed").RequireAuthorization();
        return app;
    }

    private static async Task<Results<Ok<PagedResponse<DiaryEntryResponse>>, ValidationProblem>> GetFeed(
        [AsParameters] PageQuery page,
        ClaimsPrincipal principal,
        DiaryEntryReader reader,
        CancellationToken cancellationToken)
    {
        if (page.Validate() is { } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        return TypedResults.Ok(await reader.GetFeedAsync(principal.GetUserId(), page, cancellationToken));
    }
}
