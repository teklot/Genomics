using Genomics;

public class GenomeIntervalTests
{
    [Fact]
    public void Length_SingleBase() =>
        Assert.Equal(1, GenomeInterval.FromOneBasedInclusive(1, 1).Length);

    [Fact]
    public void Length_MultipleBases() =>
        Assert.Equal(6, GenomeInterval.FromOneBasedInclusive(5, 10).Length);

    [Fact]
    public void Length_HalfOpen() =>
        Assert.Equal(10, GenomeInterval.FromZeroBasedHalfOpen(0, 10).Length);

    [Fact]
    public void Conversion_OneBasedToZeroBased()
    {
        var interval = GenomeInterval.FromOneBasedInclusive(1, 10);
        Assert.Equal(0, interval.ZeroBasedStart);
        Assert.Equal(10, interval.ZeroBasedEndExclusive);
    }

    [Fact]
    public void Conversion_HalfOpenToOneBased()
    {
        var interval = GenomeInterval.FromZeroBasedHalfOpen(0, 10);
        Assert.Equal(1, interval.OneBasedStart);
        Assert.Equal(10, interval.OneBasedEndInclusive);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(-1, 5)]
    public void FromOneBasedInclusive_ThrowsWhenStartBelowOne(int start, int end) =>
        Assert.Throws<GenomicsValidationException>(() => GenomeInterval.FromOneBasedInclusive(start, end));

    [Fact]
    public void FromOneBasedInclusive_ThrowsWhenEndBeforeStart() =>
        Assert.Throws<GenomicsValidationException>(() => GenomeInterval.FromOneBasedInclusive(5, 4));

    [Fact]
    public void FromZeroBasedHalfOpen_ThrowsWhenStartNegative() =>
        Assert.Throws<GenomicsValidationException>(() => GenomeInterval.FromZeroBasedHalfOpen(-1, 5));

    [Fact]
    public void FromZeroBasedHalfOpen_ThrowsWhenEmpty() =>
        Assert.Throws<GenomicsValidationException>(() => GenomeInterval.FromZeroBasedHalfOpen(5, 5));

    [Fact]
    public void FromZeroBasedHalfOpen_ThrowsWhenEndBeforeStart() =>
        Assert.Throws<GenomicsValidationException>(() => GenomeInterval.FromZeroBasedHalfOpen(5, 4));

    [Fact]
    public void Contains_InclusiveEndpoints()
    {
        var interval = GenomeInterval.FromOneBasedInclusive(1, 10);
        Assert.True(interval.Contains(GenomePosition.FromOneBased(1)));
        Assert.True(interval.Contains(GenomePosition.FromOneBased(10)));
    }

    [Fact]
    public void Contains_OutsideRange() =>
        Assert.False(GenomeInterval.FromOneBasedInclusive(1, 10).Contains(GenomePosition.FromOneBased(11)));

    [Fact]
    public void Contains_InvalidPosition() =>
        Assert.False(GenomeInterval.FromOneBasedInclusive(1, 10).Contains(default(GenomePosition)));

    [Fact]
    public void Contains_SubsetInterval() =>
        Assert.True(GenomeInterval.FromOneBasedInclusive(1, 10).Contains(GenomeInterval.FromOneBasedInclusive(3, 7)));

    [Fact]
    public void Contains_SupersetInterval() =>
        Assert.False(GenomeInterval.FromOneBasedInclusive(3, 7).Contains(GenomeInterval.FromOneBasedInclusive(1, 10)));

    [Fact]
    public void Overlaps_SharedSingleBase()
    {
        var left = GenomeInterval.FromOneBasedInclusive(1, 5);
        var right = GenomeInterval.FromOneBasedInclusive(5, 10);
        Assert.True(left.Overlaps(right));
        Assert.True(right.Overlaps(left));
    }

    [Fact]
    public void Overlaps_AdjacentIntervalsDoNotOverlap()
    {
        var left = GenomeInterval.FromOneBasedInclusive(1, 5);
        var right = GenomeInterval.FromOneBasedInclusive(6, 10);
        Assert.False(left.Overlaps(right));
        Assert.False(right.Overlaps(left));
    }

    [Fact]
    public void Overlaps_IdenticalIntervals() =>
        Assert.True(GenomeInterval.FromOneBasedInclusive(1, 10).Overlaps(GenomeInterval.FromOneBasedInclusive(1, 10)));

    [Fact]
    public void Default_IsInvalid() =>
        Assert.False(default(GenomeInterval).IsValid);

    [Fact]
    public void Equality_OneBasedAndHalfOpenFactoriesAgree() =>
        Assert.Equal(GenomeInterval.FromOneBasedInclusive(1, 10), GenomeInterval.FromZeroBasedHalfOpen(0, 10));

    [Fact]
    public void Inequality_DifferentRanges() =>
        Assert.NotEqual(GenomeInterval.FromOneBasedInclusive(1, 10), GenomeInterval.FromOneBasedInclusive(1, 11));

    [Fact]
    public void Comparison_OrdersByStartThenEnd()
    {
        Assert.True(GenomeInterval.FromOneBasedInclusive(1, 10) < GenomeInterval.FromOneBasedInclusive(2, 10));
        Assert.True(GenomeInterval.FromOneBasedInclusive(1, 9) < GenomeInterval.FromOneBasedInclusive(1, 10));
    }

    [Fact]
    public void ToString_RendersInclusiveRange() =>
        Assert.Equal("1-10", GenomeInterval.FromOneBasedInclusive(1, 10).ToString());
}