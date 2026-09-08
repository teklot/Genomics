using Genomics;

public class GenomeIntervalAlgebraTests
{
    private static GenomeInterval I(int start, int end) => GenomeInterval.FromOneBasedInclusive(start, end);

    [Fact]
    public void DistanceTo_IdenticalIntervals_IsZero() => Assert.Equal(0, I(1, 5).DistanceTo(I(1, 5)));

    [Fact]
    public void DistanceTo_OverlappingIntervals_IsZero() => Assert.Equal(0, I(1, 5).DistanceTo(I(4, 10)));

    [Fact]
    public void DistanceTo_SharedSingleBase_IsZero() => Assert.Equal(0, I(1, 5).DistanceTo(I(5, 10)));

    [Fact]
    public void DistanceTo_AdjacentIntervals_IsZero() => Assert.Equal(0, I(1, 5).DistanceTo(I(6, 10)));

    [Fact]
    public void DistanceTo_GapOfOneBase() => Assert.Equal(1, I(1, 5).DistanceTo(I(7, 10)));

    [Fact]
    public void DistanceTo_LargeGap() => Assert.Equal(9, I(1, 5).DistanceTo(I(15, 20)));

    [Fact]
    public void DistanceTo_IsSymmetricAcrossArgumentOrder() => Assert.Equal(4, I(1, 5).DistanceTo(I(10, 20)));

    [Fact]
    public void DistanceTo_InvalidOther_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => I(1, 5).DistanceTo(default(GenomeInterval)));

    [Fact]
    public void Intersect_SharesSingleBase() => Assert.Equal(I(5, 5), I(1, 5).Intersect(I(5, 10)));

    [Fact]
    public void Intersect_ContainedInOther() => Assert.Equal(I(3, 7), I(3, 7).Intersect(I(1, 10)));

    [Fact]
    public void Intersect_PartialOverlap() => Assert.Equal(I(4, 8), I(1, 8).Intersect(I(4, 12)));

    [Fact]
    public void Intersect_Identical() => Assert.Equal(I(1, 10), I(1, 10).Intersect(I(1, 10)));

    [Fact]
    public void Intersect_Disjoint_IsNull() => Assert.Null(I(1, 5).Intersect(I(6, 10)));

    [Fact]
    public void Intersect_InvalidOther_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => I(1, 5).Intersect(default(GenomeInterval)));

    [Fact]
    public void Merge_OverlappingSpans()
    {
        var merged = I(1, 8).Merge(I(4, 12));
        Assert.Equal(I(1, 12), merged);
    }

    [Fact]
    public void Merge_AdjacentSpans() => Assert.Equal(I(1, 10), I(1, 5).Merge(I(6, 10)));

    [Fact]
    public void Merge_ContainedSpan() => Assert.Equal(I(1, 10), I(1, 10).Merge(I(3, 7)));

    [Fact]
    public void Merge_Identical() => Assert.Equal(I(1, 10), I(1, 10).Merge(I(1, 10)));

    [Fact]
    public void Merge_GappedSpans_IsNull() => Assert.Null(I(1, 5).Merge(I(7, 10)));

    [Fact]
    public void Merge_InvalidOther_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => I(1, 5).Merge(default(GenomeInterval)));

    [Fact]
    public void Subtract_NoOverlap_ReturnsSinglePiece()
    {
        var sub = I(1, 5).Subtract(I(7, 10));
        Assert.Equal(1, sub.Count);
        Assert.Equal(I(1, 5), sub.Left);
        Assert.Null(sub.Right);
        Assert.Equal(new[] { I(1, 5) }, sub.Pieces);
    }

    [Fact]
    public void Subtract_CarvesMiddle_ReturnsTwoPieces()
    {
        var sub = I(1, 10).Subtract(I(4, 7));
        Assert.Equal(2, sub.Count);
        Assert.Equal(I(1, 3), sub.Left);
        Assert.Equal(I(8, 10), sub.Right);
    }

    [Fact]
    public void Subtract_ClipsLeftEdge_TotallyRemovesRightEdge()
    {
        var sub = I(1, 10).Subtract(I(4, 20));
        Assert.Equal(1, sub.Count);
        Assert.Equal(I(1, 3), sub.Left);
        Assert.Null(sub.Right);
    }

    [Fact]
    public void Subtract_CoversLeftEdge_LeavesRightPiece()
    {
        var sub = I(1, 10).Subtract(I(1, 5));
        Assert.Equal(1, sub.Count);
        Assert.Null(sub.Left);
        Assert.Equal(I(6, 10), sub.Right);
    }

    [Fact]
    public void Subtract_ClipsRightEdge_WhenOtherStartsInside()
    {
        var sub = I(1, 10).Subtract(I(6, 10));
        Assert.Equal(1, sub.Count);
        Assert.Equal(I(1, 5), sub.Left);
        Assert.Null(sub.Right);
    }

    [Fact]
    public void Subtract_Identical_IsEmpty()
    {
        var sub = I(1, 10).Subtract(I(1, 10));
        Assert.Equal(0, sub.Count);
        Assert.True(sub.IsEmpty);
        Assert.Empty(sub.Pieces);
    }

    [Fact]
    public void Subtract_SwallowedByOther_IsEmpty()
    {
        var sub = I(3, 7).Subtract(I(1, 10));
        Assert.Equal(0, sub.Count);
        Assert.True(sub.IsEmpty);
    }

    [Fact]
    public void Subtract_OtherSharesSingleBase()
    {
        var sub = I(1, 10).Subtract(I(10, 20));
        Assert.Equal(1, sub.Count);
        Assert.Equal(I(1, 9), sub.Left);
    }

    [Fact]
    public void Subtract_InvalidOther_Throws() =>
        Assert.Throws<GenomicsValidationException>(() => I(1, 5).Subtract(default(GenomeInterval)));

    [Fact]
    public void Default_Algebra_ThrowsOnInvalidReceiver()
    {
        Assert.Throws<GenomicsValidationException>(() => default(GenomeInterval).DistanceTo(I(1, 5)));
        Assert.Throws<GenomicsValidationException>(() => default(GenomeInterval).Intersect(I(1, 5)));
        Assert.Throws<GenomicsValidationException>(() => default(GenomeInterval).Merge(I(1, 5)));
        Assert.Throws<GenomicsValidationException>(() => default(GenomeInterval).Subtract(I(1, 5)));
    }
}