using Genomics;

public class GenomePositionTests
{
    [Fact]
    public void FromOneBased_PreservesValue() =>
        Assert.Equal(12345, GenomePosition.FromOneBased(12345).OneBased);

    [Fact]
    public void FromZeroBased_PreservesValue() =>
        Assert.Equal(0, GenomePosition.FromZeroBased(0).ZeroBased);

    [Fact]
    public void OneBasedToZeroBased() =>
        Assert.Equal(0, GenomePosition.FromOneBased(1).ZeroBased);

    [Fact]
    public void ZeroBasedToOneBased() =>
        Assert.Equal(1, GenomePosition.FromZeroBased(0).OneBased);

    [Fact]
    public void RoundTrip_FromOneBased()
    {
        var position = GenomePosition.FromOneBased(12345);
        Assert.Equal(12345, position.ZeroBased + 1);
    }

    [Fact]
    public void RoundTrip_FromZeroBased()
    {
        var position = GenomePosition.FromZeroBased(999);
        Assert.Equal(999, position.OneBased - 1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void FromOneBased_ThrowsBelowOne(int value) =>
        Assert.Throws<GenomicsValidationException>(() => GenomePosition.FromOneBased(value));

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    public void FromZeroBased_ThrowsBelowZero(int value) =>
        Assert.Throws<GenomicsValidationException>(() => GenomePosition.FromZeroBased(value));

    [Fact]
    public void FromZeroBased_ThrowsAtIntMax() =>
        Assert.Throws<GenomicsValidationException>(() => GenomePosition.FromZeroBased(int.MaxValue));

    [Fact]
    public void MaxOneBased_IsRepresentable() =>
        Assert.Equal(int.MaxValue, GenomePosition.FromOneBased(int.MaxValue).OneBased);

    [Fact]
    public void Default_IsInvalid() =>
        Assert.False(default(GenomePosition).IsValid);

    [Fact]
    public void Equality_MatchingValuesAreEqual() =>
        Assert.Equal(GenomePosition.FromOneBased(5), GenomePosition.FromOneBased(5));

    [Fact]
    public void Equality_OneBasedAndZeroBasedFactoriesAgree() =>
        Assert.Equal(GenomePosition.FromOneBased(10), GenomePosition.FromZeroBased(9));

    [Fact]
    public void Inequality_DifferentValuesNotEqual() =>
        Assert.NotEqual(GenomePosition.FromOneBased(5), GenomePosition.FromOneBased(6));

    [Fact]
    public void Comparison_OrdersByCoordinate()
    {
        Assert.True(GenomePosition.FromOneBased(1) < GenomePosition.FromOneBased(2));
        Assert.True(GenomePosition.FromOneBased(2) > GenomePosition.FromOneBased(1));
        Assert.True(GenomePosition.FromOneBased(1) <= GenomePosition.FromOneBased(1));
        Assert.True(GenomePosition.FromOneBased(1) >= GenomePosition.FromOneBased(1));
    }

    [Fact]
    public void CompareTo_MirrorsOperators()
    {
        var a = GenomePosition.FromOneBased(1);
        var b = GenomePosition.FromOneBased(2);
        Assert.True(a.CompareTo(b) < 0);
        Assert.True(b.CompareTo(a) > 0);
        Assert.Equal(0, a.CompareTo(GenomePosition.FromOneBased(1)));
    }

    [Fact]
    public void ToString_ReturnsOneBasedValue() =>
        Assert.Equal("12345", GenomePosition.FromOneBased(12345).ToString());
}