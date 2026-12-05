using Filmog.Domain.Common;
using Filmog.Domain.Diary;

namespace Filmog.UnitTests.Diary;

public class RatingTests
{
    [Theory]
    [InlineData(0.5, 1)]
    [InlineData(1.0, 2)]
    [InlineData(3.5, 7)]
    [InlineData(5.0, 10)]
    public void FromStars_accepts_half_star_steps(double stars, int expectedHalfStars)
    {
        // InlineData não aceita decimal (atributos só aceitam constantes de tipos primitivos),
        // então recebemos double e convertemos.
        var rating = Rating.FromStars((decimal)stars);

        Assert.Equal(expectedHalfStars, rating.HalfStars);
        Assert.Equal((decimal)stars, rating.Stars);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(4.3)]
    [InlineData(5.5)]
    public void FromStars_rejects_invalid_values(double stars)
    {
        var exception = Assert.Throws<DomainValidationException>(() => Rating.FromStars((decimal)stars));

        Assert.Equal("rating", exception.Field);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void FromHalfStars_rejects_out_of_range(int halfStars)
    {
        Assert.Throws<DomainValidationException>(() => Rating.FromHalfStars(halfStars));
    }

    [Fact]
    public void Ratings_with_same_value_are_equal()
    {
        Assert.Equal(Rating.FromStars(4.5m), Rating.FromHalfStars(9));
    }
}
