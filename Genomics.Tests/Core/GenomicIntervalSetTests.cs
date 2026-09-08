using Genomics;

public class GenomicIntervalSetTests
{
    private static GenomeInterval I(int start, int end) => GenomeInterval.FromOneBasedInclusive(start, end);

    private static GenomicIntervalSet S(params GenomeInterval[] intervals) => new(intervals);

    [Fact]
    public void Ctor_NormalizesUnsortedInput()
    {
        var set = S(I(5, 10), I(1, 3));
        Assert.Equal(new[] { I(1, 3), I(5, 10) }, set);
    }

    [Fact]
    public void Ctor_MergesOverlappingAndAdjacentSpans()
    {
        var set = S(I(1, 5), I(4, 8), I(10, 12), I(13, 15));
        Assert.Equal(new[] { I(1, 8), I(10, 15) }, set);
    }

    [Fact]
    public void Ctor_DuplicatesCollapse()
    {
        var set = S(I(1, 10), I(1, 10));
        Assert.Equal(new[] { I(1, 10) }, set);
    }

    [Fact]
    public void Ctor_EmptyInput_IsEmpty()
    {
        var set = new GenomicIntervalSet(Array.Empty<GenomeInterval>());
        Assert.True(set.IsEmpty);
        Assert.Equal(0, set.Count);
    }

    [Fact]
    public void Ctor_NullInput_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new GenomicIntervalSet(null!));

    [Fact]
    public void Ctor_InvalidInterval_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => S(I(1, 10), default(GenomeInterval)));

    [Fact]
    public void Count_ReturnsSpanCount()
    {
        var set = S(I(1, 5), I(8, 10));
        Assert.Equal(2, set.Count);
    }

    [Fact]
    public void Contains_Position_Inside() => Assert.True(S(I(1, 5), I(8, 10)).Contains(GenomePosition.FromOneBased(9)));

    [Fact]
    public void Contains_Position_InGap_IsFalse() => Assert.False(S(I(1, 5), I(8, 10)).Contains(GenomePosition.FromOneBased(6)));

    [Fact]
    public void Contains_InvalidPosition_IsFalse() => Assert.False(S(I(1, 5)).Contains(default(GenomePosition)));

    [Fact]
    public void Contains_Interval_FullyCoveredBySingleSpan() => Assert.True(S(I(1, 10)).Contains(I(3, 8)));

    [Fact]
    public void Contains_Interval_AcrossGap_IsFalse() => Assert.False(S(I(1, 5), I(8, 10)).Contains(I(4, 9)));

    [Fact]
    public void Contains_InvalidInterval_IsFalse() => Assert.False(S(I(1, 5)).Contains(default(GenomeInterval)));

    [Fact]
    public void Overlaps_EdgeTouchingSpan() => Assert.True(S(I(1, 10)).Overlaps(I(5, 15)));

    [Fact]
    public void Overlaps_WithinGap_IsFalse() => Assert.False(S(I(1, 5), I(8, 10)).Overlaps(I(6, 7)));

    [Fact]
    public void Union_CombinesAndNormalizes()
    {
        var left = S(I(1, 3), I(10, 20));
        var right = S(I(3, 5), I(15, 30));
        Assert.Equal(new[] { I(1, 5), I(10, 30) }, left.Union(right));
    }

    [Fact]
    public void Union_EmptyAndFull_FollowsOperands()
    {
        var empty = new GenomicIntervalSet(Array.Empty<GenomeInterval>());
        var full = S(I(1, 10));
        Assert.Equal(new[] { I(1, 10) }, full.Union(empty));
        Assert.Equal(new[] { I(1, 10) }, empty.Union(full));
        Assert.True(empty.Union(empty).IsEmpty);
    }

    [Fact]
    public void Intersect_ComputesSharedSpans()
    {
        var left = S(I(1, 10), I(20, 30));
        var right = S(I(5, 25), I(40, 50));
        Assert.Equal(new[] { I(5, 10), I(20, 25) }, left.Intersect(right));
    }

    [Fact]
    public void Intersect_DisjointSets_IsEmpty()
    {
        var left = S(I(1, 5));
        var right = S(I(6, 10));
        Assert.True(left.Intersect(right).IsEmpty);
    }

    [Fact]
    public void Subtract_RemovesMiddleSpans()
    {
        var left = S(I(1, 10));
        var right = S(I(4, 6), I(8, 9));
        Assert.Equal(new[] { I(1, 3), I(7, 7), I(10, 10) }, left.Subtract(right));
    }

    [Fact]
    public void Subtract_DisjointSet_ReturnsOriginal() =>
        Assert.Equal(new[] { I(1, 5) }, S(I(1, 5)).Subtract(S(I(7, 10))));

    [Fact]
    public void Subtract_EmptySet_ReturnsOriginal()
    {
        var empty = new GenomicIntervalSet(Array.Empty<GenomeInterval>());
        Assert.Equal(new[] { I(1, 5) }, S(I(1, 5)).Subtract(empty));
    }

    [Fact]
    public void Complement_ReturnsUncoveredPortions()
    {
        var set = S(I(3, 7), I(10, 15));
        var within = I(1, 20);
        Assert.Equal(new[] { I(1, 2), I(8, 9), I(16, 20) }, set.Complement(within));
    }

    [Fact]
    public void Complement_FullyCoveredWithin_IsEmpty() =>
        Assert.True(S(I(1, 10)).Complement(I(2, 9)).IsEmpty);

    [Fact]
    public void Complement_UncoveredSet_ReturnsWholeFrame()
    {
        var empty = new GenomicIntervalSet(Array.Empty<GenomeInterval>());
        Assert.Equal(new[] { I(1, 20) }, empty.Complement(I(1, 20)));
    }

    [Fact]
    public void Complement_BoundingOutsideSpans()
    {
        var set = S(I(100, 200));
        Assert.Equal(new[] { I(1, 20) }, set.Complement(I(1, 20)));
    }

    [Fact]
    public void Complement_InvalidFrame_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => S(I(1, 5)).Complement(default(GenomeInterval)));

    [Fact]
    public void Enumeration_IsDeterministic()
    {
        var set = S(I(8, 10), I(1, 3), I(20, 30), I(1, 5));
        Assert.Equal(new[] { I(1, 5), I(8, 10), I(20, 30) }, set);
    }

    [Fact]
    public void ToString_ListsMergedSpans() =>
        Assert.Equal("1-3; 5-10", S(I(5, 10), I(1, 3)).ToString());
}