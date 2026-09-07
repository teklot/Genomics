using Genomics;

public class ChromosomeNameTests
{
    [Theory]
    [InlineData("chr1", "1")]
    [InlineData("CHR1", "1")]
    [InlineData("chrX", "X")]
    [InlineData("chrMT", "MT")]
    [InlineData("1", "1")]
    [InlineData("22", "22")]
    public void Normalize_StripsPrefix(string raw, string expected) =>
        Assert.Equal(expected, ChromosomeName.Normalize(raw));

    [Theory]
    [InlineData("chrchr1", "chr1")]
    [InlineData("mychr", "mychr")]
    [InlineData("mt", "mt")]
    public void Normalize_StripsExactlyOneLeadingPrefix(string raw, string expected) =>
        Assert.Equal(expected, ChromosomeName.Normalize(raw));

    [Fact]
    public void Normalize_NullReturnsNull() =>
        Assert.Null(ChromosomeName.Normalize(null));

    [Theory]
    [InlineData("chr1", "1")]
    [InlineData("chr1", "CHR1")]
    [InlineData("X", "chrX")]
    [InlineData("1", "1")]
    public void Equals_VariantsOfSameChromosome(string left, string right) =>
        Assert.True(ChromosomeName.Equals(left, right));

    [Theory]
    [InlineData("1", "2")]
    [InlineData("1", "chr2")]
    [InlineData("chr1", "chr10")]
    [InlineData(null, "1")]
    [InlineData("1", null)]
    [InlineData("1", "")]
    public void Equals_VariantsOfDifferentChromosomes(string? left, string? right) =>
        Assert.False(ChromosomeName.Equals(left, right));
}