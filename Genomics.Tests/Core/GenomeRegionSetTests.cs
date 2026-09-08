using Genomics;

public class GenomeRegionSetTests
{
    private static Chromosome Chr(string name, long length = 1_000_000L) => new(name, length);

    private static GenomeRegion R(Chromosome chromosome, int start, int end)
        => GenomeRegion.FromOneBasedInclusive(chromosome, start, end);

    private static GenomeRegionSet S(params GenomeRegion[] regions) => new(regions);

    [Fact]
    public void Ctor_GroupsRegionsByChromosome()
    {
        var set = S(R(Chr("chr1"), 1, 5), R(Chr("chr2"), 10, 20), R(Chr("chr1"), 7, 9));
        Assert.Equal(2, set.ChromosomeCount);
        Assert.Equal(3, set.Count);
    }

    [Fact]
    public void Ctor_NormalizesWithinEachChromosome()
    {
        var set = S(R(Chr("chr1"), 1, 5), R(Chr("chr1"), 4, 8));
        Assert.Equal(new[] { R(Chr("chr1"), 1, 8) }, set);
    }

    [Fact]
    public void Ctor_EquivalentChromosomeNamesShareGroup()
    {
        var set = S(R(Chr("chr1"), 1, 5), R(Chr("1"), 7, 9));
        Assert.Equal(1, set.ChromosomeCount);
        Assert.Equal(2, set.Count);
    }

    [Fact]
    public void Ctor_EmptyInput_IsEmpty()
    {
        var set = new GenomeRegionSet(Array.Empty<GenomeRegion>());
        Assert.True(set.IsEmpty);
        Assert.Equal(0, set.Count);
        Assert.Equal(0, set.ChromosomeCount);
    }

    [Fact]
    public void Ctor_NullInput_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new GenomeRegionSet(null!));

    [Fact]
    public void Ctor_InvalidRegion_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => S(default(GenomeRegion)));

    [Fact]
    public void Contains_RegionOnCoveredChromosome() =>
        Assert.True(S(R(Chr("chr1"), 1, 10)).Contains(R(Chr("chr1"), 3, 8)));

    [Fact]
    public void Contains_RegionOnOtherChromosome_IsFalse() =>
        Assert.False(S(R(Chr("chr1"), 1, 10)).Contains(R(Chr("chr2"), 3, 8)));

    [Fact]
    public void Contains_RegionAcrossGap_IsFalse() =>
        Assert.False(S(R(Chr("chr1"), 1, 5), R(Chr("chr1"), 8, 10)).Contains(R(Chr("chr1"), 4, 9)));

    [Fact]
    public void Overlaps_RegionOnCoveredChromosome() =>
        Assert.True(S(R(Chr("chr1"), 1, 10)).Overlaps(R(Chr("chr1"), 9, 15)));

    [Fact]
    public void Overlaps_RegionInGap_IsFalse() =>
        Assert.False(S(R(Chr("chr1"), 1, 5), R(Chr("chr1"), 8, 10)).Overlaps(R(Chr("chr1"), 6, 7)));

    [Fact]
    public void Union_MergesOnlyWithinSameChromosome()
    {
        var left = S(R(Chr("chr1"), 1, 5), R(Chr("chr2"), 10, 20));
        var right = S(R(Chr("chr1"), 4, 8));
        var union = left.Union(right);
        Assert.Equal(new[] { R(Chr("chr1"), 1, 8), R(Chr("chr2"), 10, 20) }, union);
    }

    [Fact]
    public void Intersect_AcrossChromosomes_YieldsNothing()
    {
        var left = S(R(Chr("chr1"), 1, 10));
        var right = S(R(Chr("chr2"), 1, 10));
        Assert.True(left.Intersect(right).IsEmpty);
    }

    [Fact]
    public void Intersect_SameChromosome()
    {
        var left = S(R(Chr("chr1"), 1, 10), R(Chr("chr1"), 20, 30));
        var right = S(R(Chr("chr1"), 5, 25));
        Assert.Equal(new[] { R(Chr("chr1"), 5, 10), R(Chr("chr1"), 20, 25) }, left.Intersect(right));
    }

    [Fact]
    public void Subtract_OnlyAffectsGivenChromosome()
    {
        var left = S(R(Chr("chr1"), 1, 10), R(Chr("chr2"), 1, 10));
        var right = S(R(Chr("chr1"), 4, 6));
        Assert.Equal(new[] { R(Chr("chr1"), 1, 3), R(Chr("chr1"), 7, 10), R(Chr("chr2"), 1, 10) }, left.Subtract(right));
    }

    [Fact]
    public void Complement_WithinRegion()
    {
        var set = S(R(Chr("chr1"), 3, 7));
        var within = R(Chr("chr1"), 1, 20);
        Assert.Equal(new[] { R(Chr("chr1"), 1, 2), R(Chr("chr1"), 8, 20) }, set.Complement(within));
    }

    [Fact]
    public void Complement_OnUnregisteredChromosome_ReturnsWholeFrame()
    {
        var set = S(R(Chr("chr1"), 3, 7));
        var within = R(Chr("chr2"), 1, 20);
        Assert.Equal(new[] { R(Chr("chr2"), 1, 20) }, set.Complement(within));
    }

    [Fact]
    public void Complement_InvalidFrame_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => S(R(Chr("chr1"), 1, 5)).Complement(default(GenomeRegion)));

    [Fact]
    public void Enumeration_OrdersByChromosomeNameThenStart()
    {
        var set = S(R(Chr("chr2"), 20, 30), R(Chr("chr1"), 8, 10), R(Chr("chr1"), 1, 3));
        Assert.Equal(new[] { R(Chr("chr1"), 1, 3), R(Chr("chr1"), 8, 10), R(Chr("chr2"), 20, 30) }, set);
    }
}