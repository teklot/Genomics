using Genomics;

public class GenomeRegionAlgebraTests
{
    private static Chromosome Chr(string name, long length = 1_000_000L) => new(name, length);

    private static GenomeRegion R(Chromosome chromosome, int start, int end)
        => GenomeRegion.FromOneBasedInclusive(chromosome, start, end);

    [Fact]
    public void DistanceTo_OverlappingRegions_IsZero()
    {
        var chr = Chr("chr1");
        Assert.Equal(0, R(chr, 1, 5).DistanceTo(R(chr, 4, 10)));
    }

    [Fact]
    public void DistanceTo_AdjacentRegions_IsZero()
    {
        var chr = Chr("chr1");
        Assert.Equal(0, R(chr, 1, 5).DistanceTo(R(chr, 6, 10)));
    }

    [Fact]
    public void DistanceTo_GappedRegions()
    {
        var chr = Chr("chr1");
        Assert.Equal(2, R(chr, 1, 5).DistanceTo(R(chr, 8, 10)));
    }

    [Fact]
    public void DistanceTo_AcrossChromosomes_IsNull() =>
        Assert.Null(R(Chr("chr1"), 1, 5).DistanceTo(R(Chr("chr2"), 1, 5)));

    [Fact]
    public void Intersect_SameChromosomePartialOverlap() =>
        Assert.Equal(R(Chr("chr1"), 4, 8), R(Chr("chr1"), 1, 8).Intersect(R(Chr("chr1"), 4, 12)));

    [Fact]
    public void Intersect_AcrossChromosomes_IsNull() =>
        Assert.Null(R(Chr("chr1"), 1, 10).Intersect(R(Chr("chr2"), 1, 10)));

    [Fact]
    public void Intersect_DisjointRegions_IsNull() =>
        Assert.Null(R(Chr("chr1"), 1, 5).Intersect(R(Chr("chr1"), 6, 10)));

    [Fact]
    public void Merge_SameChromosomeOverlapping() =>
        Assert.Equal(R(Chr("chr1"), 1, 12), R(Chr("chr1"), 1, 8).Merge(R(Chr("chr1"), 6, 12)));

    [Fact]
    public void Merge_AcrossChromosomes_IsNull() =>
        Assert.Null(R(Chr("chr1"), 1, 10).Merge(R(Chr("chr2"), 1, 10)));

    [Fact]
    public void Merge_GappedRegions_SameChromosome_IsNull() =>
        Assert.Null(R(Chr("chr1"), 1, 5).Merge(R(Chr("chr1"), 7, 10)));

    [Fact]
    public void Subtract_CarvesMiddle_ReturnsTwoPieces()
    {
        var chr = Chr("chr1");
        var sub = R(chr, 1, 10).Subtract(R(chr, 4, 7));
        Assert.Equal(2, sub.Count);
        Assert.Equal(R(chr, 1, 3), sub.Left);
        Assert.Equal(R(chr, 8, 10), sub.Right);
    }

    [Fact]
    public void Subtract_IdenticalRegions_IsEmpty()
    {
        var chr = Chr("chr1");
        var sub = R(chr, 1, 10).Subtract(R(chr, 1, 10));
        Assert.Equal(0, sub.Count);
        Assert.True(sub.IsEmpty);
        Assert.Empty(sub.Pieces);
    }

    [Fact]
    public void Subtract_AcrossChromosomes_ReturnsOriginalRegion()
    {
        var chr1 = Chr("chr1");
        var sub = R(chr1, 1, 10).Subtract(R(Chr("chr2"), 1, 10));
        Assert.Equal(1, sub.Count);
        Assert.Equal(R(chr1, 1, 10), sub.Left);
        Assert.Null(sub.Right);
    }

    [Fact]
    public void Subtract_OtherOnSameChromosomeButDisjoint_ReturnsOriginal()
    {
        var chr = Chr("chr1");
        var sub = R(chr, 1, 5).Subtract(R(chr, 7, 10));
        Assert.Equal(1, sub.Count);
        Assert.Equal(R(chr, 1, 5), sub.Left);
    }

    [Fact]
    public void DistanceTo_InvalidOther_Throws()
    {
        var chr = Chr("chr1");
        Assert.Throws<GenomicsValidationException>(() => R(chr, 1, 5).DistanceTo(default(GenomeRegion)));
    }

    [Fact]
    public void Default_Algebra_ThrowsOnInvalidReceiver()
    {
        var chr = Chr("chr1");
        Assert.Throws<GenomicsValidationException>(() => default(GenomeRegion).DistanceTo(R(chr, 1, 5)));
        Assert.Throws<GenomicsValidationException>(() => default(GenomeRegion).Intersect(R(chr, 1, 5)));
        Assert.Throws<GenomicsValidationException>(() => default(GenomeRegion).Merge(R(chr, 1, 5)));
        Assert.Throws<GenomicsValidationException>(() => default(GenomeRegion).Subtract(R(chr, 1, 5)));
    }
}