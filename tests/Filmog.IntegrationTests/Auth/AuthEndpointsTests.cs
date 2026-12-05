using System.Net;
using System.Net.Http.Json;

namespace Filmog.IntegrationTests.Auth;

[Collection(ApiCollection.Name)]
public class AuthEndpointsTests(FilmogApiFactory factory)
{
    private const string ValidPassword = "Passw0rd!";

    // Cada client tem seu próprio "pote" de cookies: um client = um navegador.
    private HttpClient NewClient() => factory.CreateClient();

    // Dados únicos por teste, já que todos compartilham o banco filmog_test.
    private static (string Email, string Username) UniqueUser()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        return ($"{suffix}@test.local", $"u_{suffix}");
    }

    private static Task<HttpResponseMessage> Register(
        HttpClient client, string email, string username, string password = ValidPassword) =>
        client.PostAsJsonAsync("/auth/register", new
        {
            email,
            password,
            username,
            displayName = "Pessoa de Teste",
        });

    [Fact]
    public async Task Register_creates_user_and_signs_in()
    {
        var client = NewClient();
        var (email, username) = UniqueUser();

        var response = await Register(client, email, username);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", setCookie, StringComparison.OrdinalIgnoreCase);

        var me = await client.GetFromJsonAsync<MeDto>("/auth/me");
        Assert.NotNull(me);
        Assert.Equal(username, me.Username);
        Assert.Equal(email, me.Email);
        Assert.Equal("Pessoa de Teste", me.DisplayName);
    }

    [Fact]
    public async Task Register_rejects_username_taken_with_different_case()
    {
        var (email, username) = UniqueUser();
        await Register(NewClient(), email, username);

        var response = await Register(NewClient(), "other_" + email, username.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_rejects_duplicate_email()
    {
        var (email, username) = UniqueUser();
        await Register(NewClient(), email, username);

        var response = await Register(NewClient(), email, username + "x");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_rejects_invalid_username()
    {
        var (email, _) = UniqueUser();

        var response = await Register(NewClient(), email, "joão silva");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDto>();
        Assert.NotNull(problem);
        Assert.Contains("username", problem.Errors.Keys);
    }

    [Fact]
    public async Task Register_rejects_weak_password()
    {
        var (email, username) = UniqueUser();

        var response = await Register(NewClient(), email, username, password: "fraca");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_rejects_body_with_missing_field()
    {
        var response = await NewClient().PostAsJsonAsync("/auth/register", new
        {
            email = "missing@test.local",
            password = ValidPassword,
            username = "missing_field",
            // displayName ausente
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(true)]  // login pelo e-mail
    [InlineData(false)] // login pelo username
    public async Task Login_accepts_email_or_username(bool useEmail)
    {
        var (email, username) = UniqueUser();
        await Register(NewClient(), email, username);
        var client = NewClient();

        var response = await client.PostAsJsonAsync("/auth/login", new
        {
            login = useEmail ? email : username,
            password = ValidPassword,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await client.GetFromJsonAsync<MeDto>("/auth/me");
        Assert.Equal(username, me!.Username);
    }

    [Fact]
    public async Task Login_rejects_wrong_password()
    {
        var (email, username) = UniqueUser();
        await Register(NewClient(), email, username);

        var response = await NewClient().PostAsJsonAsync("/auth/login", new { login = email, password = "Wr0ng!pass" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_without_cookie_returns_401_instead_of_redirect()
    {
        var client = factory.CreateClient(new() { AllowAutoRedirect = false });

        var response = await client.GetAsync("/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        var client = NewClient();
        var (email, username) = UniqueUser();
        await Register(client, email, username);

        var logout = await client.PostAsync("/auth/logout", content: null);
        var me = await client.GetAsync("/auth/me");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    private sealed record MeDto(Guid Id, string Username, string DisplayName, string Email);

    private sealed record ValidationProblemDto(Dictionary<string, string[]> Errors);
}
