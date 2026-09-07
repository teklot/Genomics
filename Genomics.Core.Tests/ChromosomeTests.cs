using Genomics;

public class ChromosomeTests
{
    [Fact]
    public void Constructor_ExposesNameAndLength()
    {
        var chromosome = new Chromosome("1", 1000);
        Assert.Equal("1", chromosome.Name);
        Assert.Equal(1000, chromosome.Length);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ThrowsOnBlankName(string? name) =>
        Assert.Throws<GenomicsValidationException>(() => new Chromosome(name!, 1000));

    [Fact]
    public void Constructor_ThrowsOnNonPositiveLength() =>
        Assert.Throws<GenomicsValidationException>(() => new Chromosome("1", 0));

    [Fact]
    public void IsValid_TrueForValidDefinition() =>
        Assert.True(new Chromosome("X", 1000).IsValid);

    [Fact]
    public void Equality_DoesNotUsePrefixOrCase()
    {
        Assert.Equal(new Chromosome("1", 1000), new Chromosome("chr1", 1000));
        Assert.Equal(new Chromosome("1", 1000), new Chromosome("CHR1", 1000));
    }

    [Fact]
    public void Equality_LengthIsPartOfIdentity() =>
        Assert.NotEqual(new Chromosome("1", 1000), new Chromosome("1", 2000));

    [Fact]
    public void ToString_ReturnsName() =>
        Assert.Equal("MT", new Chromosome("MT", 16569).ToString());
}