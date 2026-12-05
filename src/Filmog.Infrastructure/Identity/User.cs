using Filmog.Domain.Users;
using Microsoft.AspNetCore.Identity;
// Alias: dentro desta classe, o nome "DisplayName" se refere à propriedade (string),
// então damos outro nome ao value object do Domain para usá-lo como tipo.
using DisplayNameValue = Filmog.Domain.Users.DisplayName;

namespace Filmog.Infrastructure.Identity;

/// <summary>
/// Conta + identidade pública de um usuário. Herda do Identity os campos de autenticação
/// (e-mail, hash da senha, lockout etc.) e acrescenta o que é do Filmog. Ver ADR 0005.
/// </summary>
public sealed class User : IdentityUser<Guid>
{
    public string DisplayName { get; private set; } = null!; // preenchido pelo construtor ou pelo EF

    // Usado pelo EF Core ao carregar do banco.
    private User() { }

    public User(Username username, DisplayNameValue displayName, string email)
    {
        Id = Guid.CreateVersion7();
        UserName = username.Value;
        DisplayName = displayName.Value;
        Email = email;
    }
}
