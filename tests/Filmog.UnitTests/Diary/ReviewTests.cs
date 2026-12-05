using Filmog.Domain.Common;
using Filmog.Domain.Diary;

namespace Filmog.UnitTests.Diary;

public class ReviewTests
{
    [Fact]
    public void Create_trims_text()
    {
        Assert.Equal("Obra-prima.", Review.Create("  Obra-prima.  ").Text);
    }

    [Fact]
    public void Create_accepts_exactly_max_length()
    {
        var text = new string('a', Review.MaxLength);

        Assert.Equal(text, Review.Create(text).Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_empty_text(string text)
    {
        var exception = Assert.Throws<DomainValidationException>(() => Review.Create(text));

        Assert.Equal("review", exception.Field);
    }

    [Fact]
    public void Create_rejects_text_longer_than_max_length()
    {
        Assert.Throws<DomainValidationException>(() => Review.Create(new string('a', Review.MaxLength + 1)));
    }
}
