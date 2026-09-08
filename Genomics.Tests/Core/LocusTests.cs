using Genomics;

public class LocusTests
{
    private static readonly Chromosome Chr1 = new("1", 1000);

    [Fact]
    public void Constructor_ExposesChromosomeAndPosition()
    {
        var position = GenomePosition.FromOneBased(123);
        var locus = new Locus(Chr1, position);
        Assert.Same(Chr1, locus.Chromosome);
        Assert.Equal(position, locus.Position);
    }

    [Fact]
    public void IsValid_TrueForValidLocus() =>
        Assert.True(new Locus(Chr1, GenomePosition.FromOneBased(1)).IsValid);

    [Fact]
    public void IsValid_FalseForDefault() =>
        Assert.False(default(Locus).IsValid);

    [Fact]
    public void Equality_MatchingLociEqual() =>
        Assert.Equal(
            new Locus(Chr1, GenomePosition.FromOneBased(5)),
            new Locus(Chr1, GenomePosition.FromOneBased(5)));

    [Fact]
    public void Inequality_DifferentPositions() =>
        Assert.NotEqual(
            new Locus(Chr1, GenomePosition.FromOneBased(5)),
            new Locus(Chr1, GenomePosition.FromOneBased(6)));

    [Fact]
    public void ToString_UsesChromosomeNameAndOneBasedCoordinate() =>
        Assert.Equal("1:123", new Locus(Chr1, GenomePosition.FromOneBased(123)).ToString());
}