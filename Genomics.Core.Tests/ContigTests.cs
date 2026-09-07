using Genomics;

public class ContigTests
{
    [Fact]
    public void Constructor_ExposesIdAndLength()
    {
        var contig = new Contig("contig_1", 5000);
        Assert.Equal("contig_1", contig.Id);
        Assert.Equal(5000, contig.Length);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ThrowsOnBlankId(string? id) =>
        Assert.Throws<GenomicsValidationException>(() => new Contig(id!, 5000));

    [Fact]
    public void Constructor_ThrowsOnNonPositiveLength() =>
        Assert.Throws<GenomicsValidationException>(() => new Contig("contig_1", 0));

    [Fact]
    public void IsValid_TrueForValidDefinition() =>
        Assert.True(new Contig("contig_1", 5000).IsValid);

    [Fact]
    public void Equality_ExactMatch() =>
        Assert.Equal(new Contig("c1", 100), new Contig("c1", 100));

    [Fact]
    public void Inequality_DifferentLength() =>
        Assert.NotEqual(new Contig("c1", 100), new Contig("c1", 101));

    [Fact]
    public void ToString_ReturnsId() =>
        Assert.Equal("contig_1", new Contig("contig_1", 5000).ToString());
}