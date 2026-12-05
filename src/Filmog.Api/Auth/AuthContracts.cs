using Filmog.Infrastructure.Identity;

namespace Filmog.Api.Auth;

public sealed record RegisterRequest(string Email, string Password, string Username, string DisplayName);

/// <param name="Login">E-mail ou username.</param>
public sealed record LoginRequest(string Login, string Password);

public sealed record MeResponse(Guid Id, string Username, string DisplayName, string Email)
{
    // UserName e Email são "string?" no IdentityUser, mas sempre preenchidos no cadastro: daí o "!".
    public static MeResponse From(User user) => new(user.Id, user.UserName!, user.DisplayName, user.Email!);
}
