using Filmog.Domain.Common;
using Filmog.Domain.Users;

namespace Filmog.UnitTests.Users;

public class DisplayNameTests
{
    [Theory]
    [InlineData("Nico", "Nico")]
    [InlineData("  Ana Souza  ", "Ana Souza")]
    [InlineData("N", "N")]
    public void Create_accepts_and_trims_valid_names(string value, string expected)
    {
        Assert.Equal(expected, DisplayName.Create(value).Value);
    }

    [Fact]
    public void Create_accepts_exactly_max_length()
    {
        var value = new string('a', DisplayName.MaxLength);

        Assert.Equal(value, DisplayName.Create(value).Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_empty_names(string value)
    {
        var exception = Assert.Throws<DomainValidationException>(() => DisplayName.Create(value));

        Assert.Equal("displayName", exception.Field);
    }

    [Fact]
    public void Create_rejects_names_longer_than_max_length()
    {
        var value = new string('a', DisplayName.MaxLength + 1);

        Assert.Throws<DomainValidationException>(() => DisplayName.Create(value));
    }
}
