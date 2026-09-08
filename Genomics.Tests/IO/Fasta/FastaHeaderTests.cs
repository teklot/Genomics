using System;
using Genomics;
using Genomics.IO.Fasta;

public class FastaHeaderTests
{
    [Fact]
    public void Constructor_SplitsIdAndDescription()
    {
        var header = new FastaHeader("chr1", "GRCh38.p14 chromosome 1");
        Assert.Equal("chr1", header.Id);
        Assert.Equal("GRCh38.p14 chromosome 1", header.Description);
    }

    [Fact]
    public void Constructor_DefaultsEmptyDescription()
    {
        var header = new FastaHeader("chrM");
        Assert.Equal("", header.Description);
    }

    [Fact]
    public void Constructor_ThrowsOnNullOrWhitespaceId()
    {
        Assert.Throws<GenomicsValidationException>(() => new FastaHeader(" "));
        Assert.Throws<GenomicsValidationException>(() => new FastaHeader((string)null!));
        Assert.Throws<GenomicsValidationException>(() => new FastaHeader(""));
    }

    [Fact]
    public void ToString_OmitsDescriptionWhenEmpty() =>
        Assert.Equal("chrM", new FastaHeader("chrM").ToString());

    [Fact]
    public void ToString_JoinsWithSpace() =>
        Assert.Equal("chr1 GRCh38.p14 chromosome 1", new FastaHeader("chr1", "GRCh38.p14 chromosome 1").ToString());

    [Fact]
    public void Equality_IsStructural()
    {
        var a = new FastaHeader("chr1", "desc");
        var b = new FastaHeader("chr1", "desc");
        var c = new FastaHeader("chr1", "other");
        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }
}