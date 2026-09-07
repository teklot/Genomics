using Genomics;

public class GenomeRegionTests
{
    private static readonly Chromosome Chr1 = new("1", 1000);

    [Fact]
    public void FromOneBasedInclusive_CreatesRegion()
    {
        var region = GenomeRegion.FromOneBasedInclusive(Chr1, 100, 200);
        Assert.Same(Chr1, region.Chromosome);
        Assert.Equal(100, region.Start.OneBased);
        Assert.Equal(200, region.End.OneBased);
    }

    [Fact]
    public void FromZeroBasedHalfOpen_CreatesRegion()
    {
        var region = GenomeRegion.FromZeroBasedHalfOpen(Chr1, 99, 200);
        Assert.Equal(100, region.Start.OneBased);
        Assert.Equal(200, region.End.OneBased);
        Assert.Equal(101, region.Length);
    }

    [Fact]
    public void Length_MatchesInterval() =>
        Assert.Equal(101, GenomeRegion.FromZeroBasedHalfOpen(Chr1, 99, 200).Length);

    [Fact]
    public void IsValid_TrueForValidRegion() =>
        Assert.True(GenomeRegion.FromOneBasedInclusive(Chr1, 1, 10).IsValid);

    [Fact]
    public void IsValid_FalseForDefault() =>
        Assert.False(default(GenomeRegion).IsValid);

    [Fact]
    public void Contains_LocusOnSameChromosomeInside() =>
        Assert.True(GenomeRegion.FromOneBasedInclusive(Chr1, 1, 10).Contains(new Locus(Chr1, GenomePosition.FromOneBased(5))));

    [Fact]
    public void Contains_LocusOnSameChromosomeOutside() =>
        Assert.False(GenomeRegion.FromOneBasedInclusive(Chr1, 1, 10).Contains(new Locus(Chr1, GenomePosition.FromOneBased(11))));

    [Fact]
    public void Contains_LocusOnOtherChromosome()
    {
        var other = new Chromosome("2", 1000);
        Assert.False(GenomeRegion.FromOneBasedInclusive(Chr1, 1, 10).Contains(new Locus(other, GenomePosition.FromOneBased(5))));
    }

    [Fact]
    public void Contains_Position() =>
        Assert.True(GenomeRegion.FromOneBasedInclusive(Chr1, 1, 10).Contains(GenomePosition.FromOneBased(10)));

    [Fact]
    public void Overlaps_SameChromosomeSharedBase() =>
        Assert.True(GenomeRegion.FromOneBasedInclusive(Chr1, 1, 5).Overlaps(GenomeRegion.FromOneBasedInclusive(Chr1, 5, 10)));

    [Fact]
    public void Overlaps_SameChromosomeDisjoint() =>
        Assert.False(GenomeRegion.FromOneBasedInclusive(Chr1, 1, 5).Overlaps(GenomeRegion.FromOneBasedInclusive(Chr1, 6, 10)));

    [Fact]
    public void Overlaps_DifferentChromosomesNeverOverlap()
    {
        var other = new Chromosome("2", 1000);
        Assert.False(GenomeRegion.FromOneBasedInclusive(Chr1, 1, 10).Overlaps(GenomeRegion.FromOneBasedInclusive(other, 1, 10)));
    }

    [Fact]
    public void Equality_SameChromosomeAndInterval() =>
        Assert.Equal(GenomeRegion.FromOneBasedInclusive(Chr1, 1, 10), GenomeRegion.FromOneBasedInclusive(Chr1, 1, 10));

    [Fact]
    public void Inequality_DifferentInterval() =>
        Assert.NotEqual(GenomeRegion.FromOneBasedInclusive(Chr1, 1, 10), GenomeRegion.FromOneBasedInclusive(Chr1, 1, 11));

    [Fact]
    public void ToString_IncludesNameAndRange() =>
        Assert.Equal("1:100-200", GenomeRegion.FromOneBasedInclusive(Chr1, 100, 200).ToString());
}