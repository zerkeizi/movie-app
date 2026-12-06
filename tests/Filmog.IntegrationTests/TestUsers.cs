using System.Net.Http.Json;

namespace Filmog.IntegrationTests;

/// <summary>Helpers para criar usuários via API nos testes de integração.</summary>
public static class TestUsers
{
    public const string ValidPassword = "Passw0rd!";

    /// <summary>E-mail e username únicos, já que todos os testes compartilham o banco filmog_test.</summary>
    public static (string Email, string Username) UniqueUser()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        return ($"{suffix}@test.local", $"u_{suffix}");
    }

    /// <summary>Chama POST /auth/register. Se der certo, o client fica logado (guarda o cookie).</summary>
    public static Task<HttpResponseMessage> RegisterAsync(
        HttpClient client, string email, string username, string password = ValidPassword) =>
        client.PostAsJsonAsync("/auth/register", new
        {
            email,
            password,
            username,
            displayName = "Pessoa de Teste",
        });

    /// <summary>
    /// Cria um usuário novo e devolve um client já logado como ele (cada client = um navegador).
    /// </summary>
    public static async Task<(HttpClient Client, string Username)> CreateSignedInAsync(FilmogApiFactory factory)
    {
        var client = factory.CreateClient();
        var (email, username) = UniqueUser();

        var response = await RegisterAsync(client, email, username);
        response.EnsureSuccessStatusCode();

        return (client, username);
    }
}
