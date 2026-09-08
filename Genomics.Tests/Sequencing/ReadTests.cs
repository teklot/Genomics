using System;
using Genomics;
using Genomics.Sequences;
using Genomics.Sequencing;

public class ReadTests
{
    [Fact]
    public void ConstructsFromTypedParts()
    {
        var sequence = new DnaSequence("ACGT");
        var quality = new QualityScores("IIII");
        var read = new Read("read1", sequence, quality);
        Assert.Equal("read1", read.Name);
        Assert.Same(sequence, read.Sequence);
        Assert.Same(quality, read.Quality);
        Assert.Equal(4, read.Length);
    }

    [Fact]
    public void ConstructsFromStrings()
    {
        var read = new Read("read1", "acgt", "IIII");
        Assert.Equal("read1", read.Name);
        Assert.Equal("ACGT", read.Sequence.ToString());
        Assert.Equal("IIII", read.Quality.ToAscii());
        Assert.Equal(4, read.Length);
    }

    [Fact]
    public void ThrowsWhenLengthsDiffer()
    {
        Assert.Throws<GenomicsValidationException>(() => new Read("read1", new DnaSequence("ACGT"), new QualityScores("III")));
    }

    [Fact]
    public void ThrowsOnNullParts()
    {
        Assert.Throws<ArgumentNullException>(() => new Read(null!, new DnaSequence("ACGT"), new QualityScores("IIII")));
        Assert.Throws<ArgumentNullException>(() => new Read("read1", null!, new QualityScores("IIII")));
        Assert.Throws<ArgumentNullException>(() => new Read("read1", new DnaSequence("ACGT"), null!));
    }

    [Fact]
    public void ToStringIsFastqFourLines()
    {
        var read = new Read("read1", "ACGT", "IIII");
        Assert.Equal("@read1\nACGT\n+\nIIII\n", read.ToString());
    }

    [Fact]
    public void EqualityIsContentBased()
    {
        var a = new Read("r", "ACGT", "IIII");
        var b = new Read("r", "ACGT", "IIII");
        var differentName = new Read("s", "ACGT", "IIII");
        var differentBase = new Read("r", "ACGT", "IIIH");
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, differentName);
        Assert.NotEqual(a, differentBase);
        Assert.True(a == b);
        Assert.True(a != differentName);
    }
}