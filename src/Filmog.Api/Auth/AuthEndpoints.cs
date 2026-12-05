using System.Security.Claims;
using Filmog.Domain.Users;
using Filmog.Infrastructure.Identity;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace Filmog.Api.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth").WithTags("Auth");

        group.MapPost("/register", Register);
        group.MapPost("/login", Login);
        group.MapPost("/logout", Logout).RequireAuthorization();
        group.MapGet("/me", Me).RequireAuthorization();

        return app;
    }

    // Os parâmetros são resolvidos automaticamente: o record vem do corpo JSON,
    // UserManager/SignInManager vêm do container de DI.
    private static async Task<Results<Created<MeResponse>, ValidationProblem>> Register(
        RegisterRequest request, UserManager<User> userManager, SignInManager<User> signInManager)
    {
        // Os value objects lançam DomainValidationException (vira 400 no handler global).
        var user = new User(Username.Create(request.Username), DisplayName.Create(request.DisplayName), request.Email);

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return TypedResults.ValidationProblem(ToValidationErrors(result));
        }

        await signInManager.SignInAsync(user, isPersistent: true);

        return TypedResults.Created("/auth/me", MeResponse.From(user));
    }

    private static async Task<Results<Ok<MeResponse>, ProblemHttpResult>> Login(
        LoginRequest request, UserManager<User> userManager, SignInManager<User> signInManager)
    {
        // Username nunca contém "@", então ele basta para distinguir e-mail de username.
        var user = request.Login.Contains('@')
            ? await userManager.FindByEmailAsync(request.Login)
            : await userManager.FindByNameAsync(request.Login);

        if (user is null)
        {
            return InvalidCredentials();
        }

        var result = await signInManager.PasswordSignInAsync(
            user, request.Password, isPersistent: true, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Conta temporariamente bloqueada por excesso de tentativas. Tente novamente em alguns minutos.");
        }

        return result.Succeeded ? TypedResults.Ok(MeResponse.From(user)) : InvalidCredentials();
    }

    private static async Task<NoContent> Logout(SignInManager<User> signInManager)
    {
        await signInManager.SignOutAsync();
        return TypedResults.NoContent();
    }

    // ClaimsPrincipal = o usuário autenticado da requisição (lido do cookie pelo middleware).
    private static async Task<Results<Ok<MeResponse>, UnauthorizedHttpResult>> Me(
        ClaimsPrincipal principal, UserManager<User> userManager)
    {
        var user = await userManager.GetUserAsync(principal);

        return user is null ? TypedResults.Unauthorized() : TypedResults.Ok(MeResponse.From(user));
    }

    // Mensagem genérica de propósito: não revela se o e-mail/username existe.
    private static ProblemHttpResult InvalidCredentials() =>
        TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Credenciais inválidas.");

    private static Dictionary<string, string[]> ToValidationErrors(IdentityResult result) =>
        result.Errors
            .GroupBy(error => error.Code)
            .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray());
}
