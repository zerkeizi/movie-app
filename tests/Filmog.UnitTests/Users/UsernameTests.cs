using Filmog.Domain.Common;
using Filmog.Domain.Users;

namespace Filmog.UnitTests.Users;

public class UsernameTests
{
    [Theory]
    [InlineData("nico")]
    [InlineData("abc")]
    [InlineData("nico_123")]
    [InlineData("12345678901234567890")] // 20 caracteres
    public void Create_accepts_valid_usernames(string value)
    {
        var username = Username.Create(value);

        Assert.Equal(value, username.Value);
    }

    [Theory]
    [InlineData("Nico", "nico")]
    [InlineData("  nico  ", "nico")]
    public void Create_normalizes_to_trimmed_lowercase(string value, string expected)
    {
        Assert.Equal(expected, Username.Create(value).Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]                      // curto demais
    [InlineData("123456789012345678901")]   // 21 caracteres
    [InlineData("ni co")]                   // espaço
    [InlineData("nico@mail")]               // @
    [InlineData("joão")]                    // acento
    [InlineData("nico-silva")]              // hífen
    public void Create_rejects_invalid_format(string value)
    {
        var exception = Assert.Throws<DomainValidationException>(() => Username.Create(value));

        Assert.Equal("username", exception.Field);
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("API")] // reservado mesmo em maiúsculas
    public void Create_rejects_reserved_words(string value)
    {
        Assert.Throws<DomainValidationException>(() => Username.Create(value));
    }

    [Fact]
    public void Usernames_with_same_value_are_equal()
    {
        // Records comparam por valor, não por referência.
        Assert.Equal(Username.Create("nico"), Username.Create("NICO"));
    }
}
